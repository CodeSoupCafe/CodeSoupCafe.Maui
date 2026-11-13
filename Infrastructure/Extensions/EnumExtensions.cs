
namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  using System;

  public static class EnumExtensions
  {
    public static void HasFlagExecute<T>(this T enumerationType, Action<T> command) where T : Enum
    {
      foreach (T type in Enum.GetValues(typeof(T)))
        if (enumerationType.HasFlag(type))
          command(type);
    }
  }
}
