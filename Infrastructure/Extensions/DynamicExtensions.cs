using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  public static class DynamicExtensions
  {
    public static T GetValueOrDefault<T>(this T currentValue, T defaultValue)
    {
      return currentValue == null || currentValue.Equals(default) ? defaultValue : currentValue;
    }

    public static T GetParentByType<T>(this Element rootElement, Type baseApp)
    {
      var traversalCountMax = 10;
      var parentRef = rootElement;

      while (parentRef != null && !(parentRef.GetType() == baseApp) && --traversalCountMax > 0)
      {
        if (parentRef is T overlayPage)
          return overlayPage;

        parentRef = parentRef?.Parent;
      }

      return default;
    }
  }
}

//using System;
//using Microsoft.Maui;
//using Microsoft.Maui.Controls;
//using Microsoft.Maui.Graphics;

//namespace CodeSoupCafe.Maui.Infrastructure
//{
//  public static class DynamicExtensions
//  {
//    public static Element GetParentByType(this Element rootElement, Type baseApp, Type searchElementType)
//    {
//      var traversalCountMax = 10;
//      Element parentRef = rootElement;

//      while (parentRef != null && !(parentRef.GetType() == baseApp) && --traversalCountMax > 0)
//      {
//        if (parentRef.GetType() == searchElementType)
//          return parentRef;

//        parentRef = parentRef?.Parent;
//      }

//      return default(Element);
//    }

//    public static T GetValueOrDefault<T>(this T currentValue, T defaultValue)
//    {
//      return currentValue == null || currentValue.Equals(default(T)) ? defaultValue : currentValue;
//    }
//  }
//}