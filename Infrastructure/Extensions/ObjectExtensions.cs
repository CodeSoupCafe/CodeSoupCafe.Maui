namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  using System;
  using System.Diagnostics.CodeAnalysis;

  public static class ObjectExtensions
  {
    public static T IsNullReferenceCheck<T>([AllowNull] this T objectReference)
    {
      if (objectReference is null)
        throw new NullReferenceException(typeof(T).Name);

      return objectReference;
    }
  }
}