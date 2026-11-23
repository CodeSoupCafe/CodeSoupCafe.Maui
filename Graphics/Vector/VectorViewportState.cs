namespace CodeSoupCafe.Maui.Graphics.Vector;

/// <summary>What the user looks at, in picture space. Scale 1 fits the whole picture. Rotation is in degrees around the center.</summary>
public readonly record struct VectorViewportState(double Scale, double CenterX, double CenterY, double Rotation);

/// <summary>The scale range a viewport allows, as multiples of the fit scale.</summary>
public readonly record struct VectorScaleLimits(double Minimum, double Maximum)
{
  public const double DefaultMinimum = 1;
  public const double DefaultMaximum = 32;

  public static VectorScaleLimits Default { get; } = new(DefaultMinimum, DefaultMaximum);

  public double Clamp(double scale) => Math.Clamp(scale, Minimum, Maximum);
}
