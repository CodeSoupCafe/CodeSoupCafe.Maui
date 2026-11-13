namespace CodeSoupCafe.MoreMenu.Extensions
{
  public static class DoubleExtensions
  {
    public static bool IsInRange(this double value, double min, double max) => value >= min && value <= max;
  }
}