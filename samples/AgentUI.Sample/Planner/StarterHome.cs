namespace AgentUI.Sample.Planner;

/// <summary>The only data the planner starts with: six rooms and a home care checklist. Everything else comes from the user.</summary>
public static class StarterHome
{
  public static IReadOnlyList<PlannerRoom> Rooms { get; } =
  [
    new("kitchen", "Kitchen", 40, 40, 360, 300, "#EF8A17"),
    new("living_room", "Living room", 420, 40, 520, 420, "#3E9B57"),
    new("bedroom", "Bedroom", 960, 40, 200, 360, "#2F86D6"),
    new("bath", "Bath", 40, 360, 200, 200, "#9C4DB8"),
    new("office", "Office", 260, 480, 420, 280, "#C29A00"),
    new("garage", "Garage", 700, 480, 460, 280, "#607D8B"),
  ];

  private static readonly (string RoomId, string Title, int DueInDays)[] Checklist =
  [
    ("kitchen", "Clean the oven", 2),
    ("kitchen", "Clean the range hood filter", 9),
    ("kitchen", "Defrost the freezer", 20),
    ("kitchen", "Descale the kettle", 1),
    ("kitchen", "Empty the crumb tray", 0),
    ("kitchen", "Sharpen the knives", 14),
    ("kitchen", "Vacuum the fridge coils", 27),
    ("living_room", "Dust the bookshelves", 3),
    ("living_room", "Feed the house plants", 5),
    ("living_room", "Rotate the rug", 24),
    ("living_room", "Test the smoke alarm", 1),
    ("living_room", "Vacuum under the sofa", 6),
    ("living_room", "Wash the windows", 12),
    ("living_room", "Wipe the light switches", 8),
    ("bedroom", "Air the pillows", 4),
    ("bedroom", "Flip the mattress", 30),
    ("bedroom", "Iron the curtains", 18),
    ("bedroom", "Pack away summer clothes", 10),
    ("bedroom", "Wash the duvet", 7),
    ("bath", "Bleed the radiator", 11),
    ("bath", "Clean the shower head", 3),
    ("bath", "Replace the bath mat", 16),
    ("bath", "Seal the tile grout", 22),
    ("bath", "Unblock the sink drain", 0),
    ("office", "Back up the laptop", 2),
    ("office", "File the tax papers", 13),
    ("office", "Label the cables", 19),
    ("office", "Replace the desk lamp bulb", 5),
    ("office", "Shred the old bills", 8),
    ("garage", "Charge the drill batteries", 4),
    ("garage", "Grease the door springs", 15),
    ("garage", "Inspect the fire extinguisher", 1),
    ("garage", "Jump-test the car battery", 17),
    ("garage", "Oil the bike chain", 6),
    ("garage", "Mend the snow shovel", 9),
    ("garage", "Yearly boiler service", 25),
  ];

  /// <summary>The checklist with due days from today on.</summary>
  public static IReadOnlyList<PlannerTask> TasksFrom(DateOnly today) =>
    Checklist.Select(entry => new PlannerTask(Guid.NewGuid().ToString("N"), entry.RoomId, entry.Title, today.AddDays(entry.DueInDays))).ToList();
}
