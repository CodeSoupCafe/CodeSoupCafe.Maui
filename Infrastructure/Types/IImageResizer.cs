namespace CodeSoupCafe.Maui.Infrastructure
{
  public interface IImageResizer
  {
    byte[] ResizeImage(byte[] imageData, float width, float height);
  }
}
