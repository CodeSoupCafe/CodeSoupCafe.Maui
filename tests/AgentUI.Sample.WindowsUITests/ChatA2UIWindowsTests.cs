namespace AgentUI.Sample.WindowsUITests;

using static AgentUI.Sample.WindowsUITests.SampleAppSession;

/// <summary>The chat-a2ui steps on the Windows sample: one test per scenario, each in a new app process, with a screenshot after each checked step.</summary>
public class ChatA2UIWindowsTests
{
  [Fact]
  public void TextOnly() => Play("text-only", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("text-only - step 1 done");
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("text-only - step 2 done");
    app.Shot("text-answers");
  });

  [Fact]
  public void StreamingCard() => Play("streaming-card", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("streaming-card - step 1 done");
    app.WaitForText("Next days");
    app.Shot("card-grew");
  });

  [Fact]
  public void Tasks() => Play("tasks", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("tasks - step 1 done");
    app.WaitForText("Beach packing list");
    app.Tap("Towel");
    app.WaitForText("Changed /items/0/done to true");
    app.TypeInFirstSurfaceField("Pack the hat");
    app.WaitForText("Changed /note to Pack the hat");
    app.Tap("Add sunscreen");
    app.WaitForStatus("tasks - step 2 done");
    app.WaitForText("Sunscreen");
    app.Shot("edits-and-added-row");
  });

  [Fact]
  public void History() => Play("history", app =>
  {
    for (var turn = 1; turn <= 4; turn++)
    {
      app.TapId(NextTurnAutomationId);
      app.WaitForStatus($"history - step {turn} done");
    }

    app.Shot("history-end");
    app.WaitForText("10:00");
    app.ScrollTo("10:00");
    app.Shot("first-turn-edited");
  });

  [Fact]
  public void GatedFunction() => Play("gated-function", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("gated-function - step 1 done");
    app.Tap("Check the flight");
    app.WaitForText("Allow this action?");
    app.Shot("gate-dialog");
    app.Tap("Allow");
    app.WaitForStatus("gated-function - step 2 done");
    app.WaitForText("Flight TP1946 is on time");
    app.Shot("gate-allowed");
    app.Tap("Check the flight");
    app.WaitForText("Allow this action?");
    app.Tap("Decline");
    app.WaitForStatus("gated-function - step 3 done");
    app.WaitForText("You declined checkFlight.");
    app.Shot("gate-declined");
  });

  [Fact]
  public void RendererError() => Play("renderer-error", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("renderer-error - step 3 done");
    app.WaitForText("The renderer reported");
    app.Shot("error-answers");
  });

  [Fact]
  public void Restore() => Play("restore", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("restore - step 1 done");
    app.Tap("Vegetarian menu");
    app.WaitForText("Changed /vegetarian to true");
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("restore - step 2 done");
    app.Tap("Rice");
    app.WaitForText("Changed /items/0/have to true");
    app.TapId(ReloadAutomationId);
    app.WaitForStatus("restore - step 3 done");
    app.Shot("reloaded");
    app.Tap("Order the items");
    app.WaitForStatus("restore - step 4 done");
    app.WaitForText("Ordered");
    app.Shot("last-turn-editable");
    app.ScrollTo("Dinner party");
    app.Shot("first-turn-read-only");
  });

  [Fact]
  public void LibraryCatalog() => Play("library-catalog", app =>
  {
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("library-catalog - step 1 done");
    app.WaitForText("Your home");
    app.Shot("library-controls");
    app.TapId(NextTurnAutomationId);
    app.WaitForStatus("library-catalog - step 3 done");
    app.Shot("zoom-to-fit");
    app.Tap("Details");
    app.WaitForText("The modal opens on the page");
    app.Shot("modal");
    app.PressEscape();
  });
}
