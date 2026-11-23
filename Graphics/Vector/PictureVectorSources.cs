namespace CodeSoupCafe.Maui.Graphics.Vector;

using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Skia;
using SkiaSharp;

/// <summary>Any SKPicture an app records, for example a chart. It has no hit tester.</summary>
public sealed class PictureVectorSource(SKPicture picture) : IVectorSource
{
  public Task<VectorDocument> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(VectorDocument.FromPicture(picture));
}

/// <summary>Any MAUI IDrawable, recorded once per load into an SKPicture through the Skia canvas of Microsoft.Maui.Graphics.Skia.</summary>
public sealed class DrawableVectorSource(IDrawable drawable, RectF bounds) : IVectorSource
{
  public Task<VectorDocument> LoadAsync(CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(drawable);
    using var recorder = new SKPictureRecorder();
    var recordingCanvas = recorder.BeginRecording(new SKRect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
    drawable.Draw(new SkiaCanvas { Canvas = recordingCanvas }, bounds);
    return Task.FromResult(VectorDocument.FromPicture(recorder.EndRecording()));
  }
}
