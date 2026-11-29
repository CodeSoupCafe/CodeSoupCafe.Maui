using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Surfaces;
using Microsoft.Extensions.Time.Testing;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class SurfaceAutoSaveTests
{
  private const string SurfaceId = "form";
  private const string Create = """{"version": "1.0", "createSurface": {"surfaceId": "form", "dataModel": {"name": "", "done": false, "viewport": {}}}}""";
  private const string NamePath = "/name";
  private const string DonePath = "/done";
  private const string ViewportPath = "/viewport";
  private const string NameField = "name_field";
  private const string DoneBox = "done_box";

  private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(600);

  [Fact]
  public async Task KeyPresses_SaveOnce_OneDelayAfterTheLastKey()
  {
    var (surface, time, saves, _) = await CreateAsync();

    foreach (var text in new[] { "M", "Mi", "Mil", "Milk" })
    {
      surface.WriteUserValue(NamePath, JsonValue.Create(text), NameField);
      time.Advance(TimeSpan.FromMilliseconds(500));
    }

    saves.Should().BeEmpty();
    time.Advance(TimeSpan.FromMilliseconds(100));

    var save = saves.Should().ContainSingle().Subject;
    save.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Path = NamePath, IsViewState = false });
    save[0].Value!.GetValue<string>().Should().Be("Milk");
  }

  [Fact]
  public async Task Commit_RestartsTheSameDelay()
  {
    var (surface, time, saves, _) = await CreateAsync();

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    time.Advance(TimeSpan.FromMilliseconds(500));
    surface.Commit(NamePath, NameField);
    time.Advance(TimeSpan.FromMilliseconds(500));
    saves.Should().BeEmpty();

    time.Advance(TimeSpan.FromMilliseconds(100));
    saves.Should().ContainSingle();
  }

  [Fact]
  public async Task EditsOnTwoPaths_SaveTogether()
  {
    var (surface, time, saves, _) = await CreateAsync();

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    surface.WriteUserValue(DonePath, JsonValue.Create(true), DoneBox);
    time.Advance(Delay);

    saves.Should().ContainSingle().Which.Select(edit => edit.Path).Should().Equal(DonePath, NamePath);
  }

  [Fact]
  public async Task Flush_SavesAtOnce_AndTheTimerSavesNothingMore()
  {
    var (surface, time, saves, autoSave) = await CreateAsync();

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    await autoSave.FlushAsync();
    saves.Should().ContainSingle();

    time.Advance(Delay);
    saves.Should().ContainSingle();
  }

  [Fact]
  public async Task Flush_WithNoEdits_SavesNothing()
  {
    var (_, _, saves, autoSave) = await CreateAsync();

    await autoSave.FlushAsync();

    saves.Should().BeEmpty();
  }

  [Fact]
  public async Task AnEdit_ShowsSaving_ThenSaved_OnlyForItsEditor()
  {
    var (surface, time, _, _) = await CreateAsync();

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saving);
    surface.SaveStateOf(DoneBox).Should().Be(SurfaceSaveState.None);

    time.Advance(Delay);
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saved);
    surface.SaveStateOf(DoneBox).Should().Be(SurfaceSaveState.None);
  }

  [Fact]
  public async Task AFailedSave_ShowsNotSaved_AndTheNextEditSavesBothPaths()
  {
    var (surface, time, saves, _) = await CreateAsync(failFirst: true);

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    time.Advance(Delay);
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.NotSaved);
    saves.Should().BeEmpty();

    surface.WriteUserValue(DonePath, JsonValue.Create(true), DoneBox);
    time.Advance(Delay);

    saves.Should().ContainSingle().Which.Select(edit => edit.Path).Should().Equal(DonePath, NamePath);
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saved);
    surface.SaveStateOf(DoneBox).Should().Be(SurfaceSaveState.Saved);
  }

  [Fact]
  public async Task AnEditDuringASave_KeepsItsEditorSaving_AndSavesNext()
  {
    var gate = new TaskCompletionSource();
    var surface = await CreateSurfaceAsync();
    var time = new FakeTimeProvider();
    var saves = new List<IReadOnlyList<SurfaceEdit>>();
    await using var autoSave = new SurfaceAutoSave(
      surface,
      async (_, edits, _) =>
      {
        saves.Add(edits);
        if (saves.Count == 1)
        {
          await gate.Task;
        }
      },
      Delay,
      time);

    surface.WriteUserValue(NamePath, JsonValue.Create("Mil"), NameField);
    time.Advance(Delay);
    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    gate.SetResult();
    await Task.Yield();

    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saving);
    time.Advance(Delay);
    saves.Should().HaveCount(2);
    saves[1].Single().Value!.GetValue<string>().Should().Be("Milk");
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saved);
  }

  [Fact]
  public async Task ViewState_IsMarked_AndAPathWithADataWriteIsData()
  {
    var (surface, time, saves, _) = await CreateAsync();

    surface.WriteUserValue(ViewportPath, new JsonObject { ["scale"] = 2 }, "canvas", isViewState: true);
    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField, isViewState: true);
    surface.WriteUserValue(NamePath, JsonValue.Create("Milk!"), NameField);
    time.Advance(Delay);

    saves.Should().ContainSingle().Which.Should().BeEquivalentTo(
      new[] { new { Path = NamePath, IsViewState = false }, new { Path = ViewportPath, IsViewState = true } });
  }

  [Fact]
  public async Task Dispose_SavesTheEditsThatWait()
  {
    var (surface, _, saves, autoSave) = await CreateAsync();

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    await autoSave.DisposeAsync();

    saves.Should().ContainSingle();
  }

  [Fact]
  public async Task ACancelFromTheSaveItself_IsAFailure_NotAStop()
  {
    var surface = await CreateSurfaceAsync();
    var time = new FakeTimeProvider();
    await using var autoSave = new SurfaceAutoSave(surface, (_, _, _) => throw new TaskCanceledException("database timeout"), Delay, time);

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    time.Advance(Delay);

    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.NotSaved);
    autoSave.HasPendingEdits.Should().BeTrue();
    await FluentActions.Awaiting(() => autoSave.FlushAsync()).Should().ThrowAsync<TaskCanceledException>();
    await FluentActions.Awaiting(() => autoSave.DisposeAsync().AsTask()).Should().ThrowAsync<TaskCanceledException>();
  }

  [Fact]
  public async Task AFailedFlush_Throws_AndTheEditsStillWait()
  {
    var (surface, _, saves, autoSave) = await CreateAsync(failFirst: true);

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);

    await FluentActions.Awaiting(() => autoSave.FlushAsync()).Should().ThrowAsync<IOException>();
    autoSave.HasPendingEdits.Should().BeTrue();
    await autoSave.FlushAsync();
    saves.Should().ContainSingle();
  }

  [Fact]
  public async Task AFailedSaveAtDispose_Throws()
  {
    var surface = await CreateSurfaceAsync();
    var autoSave = new SurfaceAutoSave(surface, (_, _, _) => throw new IOException("disk full"), Delay, new FakeTimeProvider());

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);

    await FluentActions.Awaiting(() => autoSave.DisposeAsync().AsTask()).Should().ThrowAsync<IOException>();
  }

  [Fact]
  public async Task AStoppedFlush_KeepsTheEdits_AndTheDelaySavesThemLater()
  {
    var surface = await CreateSurfaceAsync();
    var time = new FakeTimeProvider();
    var saves = new List<IReadOnlyList<SurfaceEdit>>();
    using var stop = new CancellationTokenSource();
    await using var autoSave = new SurfaceAutoSave(
      surface,
      (_, edits, cancellationToken) =>
      {
        if (cancellationToken.CanBeCanceled)
        {
          stop.Cancel();
          cancellationToken.ThrowIfCancellationRequested();
        }

        saves.Add(edits);
        return Task.CompletedTask;
      },
      Delay,
      time);

    surface.WriteUserValue(NamePath, JsonValue.Create("Milk"), NameField);
    await autoSave.FlushAsync(stop.Token);

    saves.Should().BeEmpty();
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saving);
    time.Advance(Delay);
    saves.Should().ContainSingle();
    surface.SaveStateOf(NameField).Should().Be(SurfaceSaveState.Saved);
  }

  [Fact]
  public async Task SetSaveState_RaisesOnlyForAChange()
  {
    var surface = await CreateSurfaceAsync();
    var changes = new List<SaveStateChangedEventArgs>();
    surface.SaveStateChanged += (_, change) => changes.Add(change);

    surface.SetSaveState([NameField], SurfaceSaveState.Saving);
    surface.SetSaveState([NameField], SurfaceSaveState.Saving);
    surface.SetSaveState([DoneBox], SurfaceSaveState.None);

    changes.Should().ContainSingle().Which.EditorKeys.Should().Equal(NameField);
  }

  [Fact]
  public async Task AnAgentUpdate_StartsNoSave()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    await processor.ProcessJsonAsync(Create, CancellationToken.None);
    processor.Surfaces.TryGet(SurfaceId, out var surface).Should().BeTrue();
    var time = new FakeTimeProvider();
    var saves = new List<IReadOnlyList<SurfaceEdit>>();
    await using var autoSave = new SurfaceAutoSave(surface, (_, edits, _) => { saves.Add(edits); return Task.CompletedTask; }, Delay, time);

    await processor.ProcessJsonAsync("""{"version": "1.0", "updateDataModel": {"surfaceId": "form", "path": "/name", "value": "Bread"}}""", CancellationToken.None);
    time.Advance(Delay);

    saves.Should().BeEmpty();
  }

  private static async Task<Surface> CreateSurfaceAsync()
  {
    var processor = new A2UIProcessor(FunctionRegistry.CreateBasic());
    (await processor.ProcessJsonAsync(Create, CancellationToken.None)).Should().BeNull();
    processor.Surfaces.TryGet(SurfaceId, out var surface).Should().BeTrue();
    return surface;
  }

  private static async Task<(Surface Surface, FakeTimeProvider Time, List<IReadOnlyList<SurfaceEdit>> Saves, SurfaceAutoSave AutoSave)> CreateAsync(bool failFirst = false)
  {
    var surface = await CreateSurfaceAsync();
    var time = new FakeTimeProvider();
    var saves = new List<IReadOnlyList<SurfaceEdit>>();
    var calls = 0;
    var autoSave = new SurfaceAutoSave(
      surface,
      (_, edits, _) =>
      {
        calls++;
        if (failFirst && calls == 1)
        {
          throw new IOException("disk full");
        }

        saves.Add(edits);
        return Task.CompletedTask;
      },
      Delay,
      time);
    return (surface, time, saves, autoSave);
  }
}
