namespace CodeSoupCafe.Maui.Sharing;

using SkiaSharp;

/// <summary>The frame color and the icon badge drawn around a QR code. The icon is a MauiImage or package file name, such as "appiconfg.png".</summary>
public sealed record QrCodeBrand(SKColor Accent, string? IconFileName);
