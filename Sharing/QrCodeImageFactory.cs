namespace CodeSoupCafe.Maui.Sharing;

using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using QRCoder;
using QRCoder.Exceptions;
using SkiaSharp;

/// <summary>Draws QR code PNGs with QRCoder. The brand frame and icon badge sit outside the QR matrix and quiet zone.</summary>
public sealed class QrCodeImageFactory : IQrCodeImageFactory
{
  private const int ModulePixels = 10;
  private const int QuietModules = 4;
  private const int HorizontalMargin = 24;
  private const int TopMargin = 20;
  private const int BottomBadgeArea = 110;
  private const int FramePadding = 10;
  private const int FrameInset = 6;
  private const float FrameStrokeWidth = 4;
  private const float FrameCornerRadius = 16;
  private const string PackageImageFolder = "Resources/Images/";

  // Strongest error correction first. The badge sits outside the matrix, so every level scans. A larger payload steps down to a level with more data room.
  private static readonly QRCodeGenerator.ECCLevel[] EccLevels =
    [QRCodeGenerator.ECCLevel.H, QRCodeGenerator.ECCLevel.Q, QRCodeGenerator.ECCLevel.M, QRCodeGenerator.ECCLevel.L];

  private readonly QrCodeBrand brand;
  private readonly ILogger<QrCodeImageFactory>? logger;
  private readonly object iconLoadLock = new();
  private Task<SKBitmap?>? iconLoad;

  public QrCodeImageFactory(QrCodeBrand brand, ILogger<QrCodeImageFactory>? logger = null)
  {
    this.brand = brand ?? throw new ArgumentNullException(nameof(brand));
    this.logger = logger;
  }

  public async Task<byte[]?> TryRenderPngAsync(byte[] payload, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(payload);

    // The QR carries the raw payload, not the share link: base64 adds a third for no gain.
    if (payload.Length > ShareConstants.MaxQrPayloadBytes)
      return null;

    var icon = await GetIconLoad().WaitAsync(cancellationToken).ConfigureAwait(false);

    // The render is CPU work; keep it off the caller's thread, which can be the UI thread.
    return await Task.Run(() => TryRender(payload, icon), cancellationToken).ConfigureAwait(false);
  }

  // A failed load is not kept, so the next render tries again.
  private Task<SKBitmap?> GetIconLoad()
  {
    lock (iconLoadLock)
    {
      if (iconLoad is null || iconLoad.IsFaulted || iconLoad.IsCanceled)
        iconLoad = LoadIconBitmapAsync();
      return iconLoad;
    }
  }

  private byte[]? TryRender(byte[] payload, SKBitmap? icon)
  {
    using var generator = new QRCodeGenerator();
    foreach (var eccLevel in EccLevels)
    {
      QRCodeData qrData;
      try
      {
        qrData = generator.CreateQrCode(payload, eccLevel);
      }
      catch (DataTooLongException)
      {
        continue;
      }

      using (qrData)
        return Render(qrData, icon);
    }

    logger?.LogWarning("QR payload of {Bytes} bytes did not fit at any error correction level", payload.Length);
    return null;
  }

  private byte[] Render(QRCodeData qrData, SKBitmap? icon)
  {
    var moduleCount = qrData.ModuleMatrix.Count;
    var qrSize = (moduleCount + (QuietModules * 2)) * ModulePixels;
    var imageWidth = qrSize + ((HorizontalMargin + FramePadding) * 2);
    var imageHeight = qrSize + TopMargin + BottomBadgeArea + (FramePadding * 2);
    var qrOriginX = HorizontalMargin + FramePadding;
    var qrOriginY = TopMargin + FramePadding;

    using var bitmap = new SKBitmap(imageWidth, imageHeight);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.White);

    DrawFrame(canvas, qrOriginX, qrOriginY, qrSize);

    using var darkPaint = new SKPaint { Color = SKColors.Black, IsAntialias = false };
    for (var row = 0; row < moduleCount; row++)
    {
      for (var column = 0; column < moduleCount; column++)
      {
        if (!qrData.ModuleMatrix[row][column])
          continue;

        canvas.DrawRect(
          qrOriginX + ((column + QuietModules) * ModulePixels),
          qrOriginY + ((row + QuietModules) * ModulePixels),
          ModulePixels,
          ModulePixels,
          darkPaint);
      }
    }

    DrawBrandBadge(canvas, imageWidth, qrOriginY, qrSize, icon);

    using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    return encoded.ToArray();
  }

  private void DrawFrame(SKCanvas canvas, float qrOriginX, float qrOriginY, float qrSize)
  {
    var frameRect = new SKRect(
      qrOriginX - FrameInset,
      qrOriginY - FrameInset,
      qrOriginX + qrSize + FrameInset,
      qrOriginY + qrSize + FrameInset);

    using var framePaint = new SKPaint
    {
      Style = SKPaintStyle.Stroke,
      StrokeWidth = FrameStrokeWidth,
      IsAntialias = true,
      Color = brand.Accent
    };

    canvas.DrawRoundRect(frameRect, FrameCornerRadius, FrameCornerRadius, framePaint);
  }

  private void DrawBrandBadge(SKCanvas canvas, int imageWidth, float qrOriginY, float qrSize, SKBitmap? icon)
  {
    var centerX = imageWidth / 2f;
    var badgeCenterY = qrOriginY + qrSize + (BottomBadgeArea * 0.5f);

    var halfIcon = Math.Clamp(qrSize * 0.16f, 52f, 96f);
    var cornerRadius = halfIcon * 0.45f;
    var whitePadding = Math.Max(8f, halfIcon * 0.34f);
    var outerHalf = halfIcon + whitePadding;

    var outerRect = new SKRect(centerX - outerHalf, badgeCenterY - outerHalf, centerX + outerHalf, badgeCenterY + outerHalf);
    using var whitePaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
    var outerRadius = cornerRadius + (whitePadding * 0.6f);
    canvas.DrawRoundRect(outerRect, outerRadius, outerRadius, whitePaint);

    var innerRect = new SKRect(centerX - halfIcon, badgeCenterY - halfIcon, centerX + halfIcon, badgeCenterY + halfIcon);

    if (icon is not null)
    {
      using var clipPath = new SKPath();
      clipPath.AddRoundRect(innerRect, cornerRadius, cornerRadius);

      canvas.Save();
      canvas.ClipPath(clipPath, antialias: true);
      canvas.DrawBitmap(icon, innerRect);
      canvas.Restore();
      return;
    }

    // No icon: an accent tile with a highlight, the same as free-friend.
    using var accentPaint = new SKPaint { Color = brand.Accent, IsAntialias = true };
    canvas.DrawRoundRect(innerRect, cornerRadius, cornerRadius, accentPaint);

    using var shinePaint = new SKPaint { Color = new SKColor(255, 255, 255, 130), IsAntialias = true };
    canvas.DrawCircle(centerX - (halfIcon * 0.28f), badgeCenterY - (halfIcon * 0.28f), halfIcon * 0.24f, shinePaint);
  }

  private async Task<SKBitmap?> LoadIconBitmapAsync()
  {
    if (string.IsNullOrWhiteSpace(brand.IconFileName))
      return null;

#if ANDROID
    // A MauiImage ships as an Android drawable, not as a package asset.
    var context = global::Android.App.Application.Context;
    var drawableName = Path.GetFileNameWithoutExtension(brand.IconFileName);
    var resourceId = context.Resources?.GetIdentifier(drawableName, "drawable", context.PackageName) ?? 0;
    if (resourceId != 0)
    {
      using var drawableStream = context.Resources!.OpenRawResource(resourceId);
      if (SKBitmap.Decode(drawableStream) is { } drawableBitmap)
        return drawableBitmap;
    }
#endif

    foreach (var candidate in new[] { brand.IconFileName, PackageImageFolder + brand.IconFileName })
    {
      if (!await FileSystem.Current.AppPackageFileExistsAsync(candidate).ConfigureAwait(false))
        continue;

      await using var stream = await FileSystem.Current.OpenAppPackageFileAsync(candidate).ConfigureAwait(false);
      if (SKBitmap.Decode(stream) is { } bitmap)
        return bitmap;
    }

    logger?.LogWarning("QR brand icon {IconFileName} was not found; the badge uses the accent color", brand.IconFileName);
    return null;
  }
}
