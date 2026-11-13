namespace CodeSoupCafe.Maui.Drawing.Commands
{
  public class RedrawViewCommand
  {
    public bool IsFullRefresh { get; set; }

    public bool IsSwapYMatrix { get; set; }

    public RedrawViewCommand(
      bool isFullRefresh = false,
      bool isSwapYMatrix = false)
    {
      IsFullRefresh = isFullRefresh;
      IsSwapYMatrix = isSwapYMatrix;
    }
  }
}