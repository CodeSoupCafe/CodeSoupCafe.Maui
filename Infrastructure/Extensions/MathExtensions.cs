using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace CodeSoupCafe.Maui.Infrastructure.Extensions
{
  public static class MathExt
  {
    public static bool IsInRange(this double target, double start, double end)
    {
      return target >= start && target <= end;
    }

    public static double Clamp(this double value, double min, double max)
    {
      return Math.Min(Math.Max(value, min), max);
    }

    public static float Clamp(this float value, float min, float max)
    {
      return Math.Min(Math.Max(value, min), max);
    }

    public static Rect GetScreenPosition(this VisualElement view, Type rootAppType)
    {
      var screenX = view.X;
      var screenY = view.Y;

      if (view.Parent.GetType() != rootAppType)
      {
        var parent = (VisualElement)view.Parent;

        while (parent != null)
        {
          screenX += parent.X;
          screenY += parent.Y;

          if (parent.Parent.GetType() == rootAppType)
            parent = null;
          else
            parent = (VisualElement)parent.Parent;
        }
      }

      return new Rect(screenX, screenY, view.Width, view.Height);
    }
  }
}