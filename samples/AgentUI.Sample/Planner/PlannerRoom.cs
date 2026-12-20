namespace AgentUI.Sample.Planner;

/// <summary>One room of the home. The rectangle is in floor plan units; the color is the room's "#RRGGBB" accent.</summary>
public sealed record PlannerRoom(string Id, string Name, int X, int Y, int Width, int Height, string AccentColor);
