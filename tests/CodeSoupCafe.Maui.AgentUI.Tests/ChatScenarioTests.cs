using AgentUI.Sample.Chat;

namespace CodeSoupCafe.Maui.AgentUI.Tests;

public class ChatScenarioTests
{
  private static readonly string ScenarioFolder = Path.Combine(AppContext.BaseDirectory, "SampleChat");

  public static TheoryData<string> BundledIds()
  {
    var data = new TheoryData<string>();
    foreach (var id in ChatScenario.BundledIds)
    {
      data.Add(id);
    }

    return data;
  }

  /// <summary>Reads one bundled scenario from the test output folder.</summary>
  public static ChatScenario Load(string id) =>
    ChatScenario.Parse(File.ReadAllText(Path.Combine(ScenarioFolder, Path.GetFileName(ChatScenario.FileName(id)))));

  [Fact]
  public void TheFolderHoldsExactlyTheBundledScenarios() =>
    Directory.EnumerateFiles(ScenarioFolder, "*.json").Select(Path.GetFileNameWithoutExtension).Should().BeEquivalentTo(ChatScenario.BundledIds);

  [Fact]
  public void BundledIdsAreUnique() =>
    ChatScenario.BundledIds.Should().OnlyHaveUniqueItems();

  [Theory]
  [MemberData(nameof(BundledIds))]
  public void EveryBundledFileParses_AndItsIdIsItsFileName(string id)
  {
    var scenario = Load(id);

    scenario.Id.Should().Be(id);
    scenario.Title.Should().NotBeNullOrWhiteSpace();
    scenario.Turns.Should().NotBeEmpty();
  }

  [Fact]
  public void OperationsWithNoSurface_FailTheParse()
  {
    const string json = """{"id":"x","title":"X","turns":[{"user":"Hi","answer":{"text":"Hello","operations":[{"version":"1.0"}]}}]}""";

    var parse = () => ChatScenario.Parse(json);

    parse.Should().Throw<InvalidDataException>().WithMessage("*no surface*");
  }

  [Theory]
  [InlineData("agentui-sample://chat/tasks", "//Chat?scenario=tasks")]
  [InlineData("agentui-sample://chat/gated-function/", "//Chat?scenario=gated-function")]
  [InlineData("agentui-sample://chat", "//Chat")]
  [InlineData("agentui-sample://other/tasks", null)]
  [InlineData("https://chat/tasks", null)]
  [InlineData("not a link", null)]
  public void DeepLink_MapsToTheChatShellRoute(string link, string? route) =>
    ChatLink.ShellRouteOf(link).Should().Be(route);

  [Fact]
  public void AScenarioWithNoTurns_FailsTheParse()
  {
    var parse = () => ChatScenario.Parse("""{"id":"x","title":"X","turns":[]}""");

    parse.Should().Throw<InvalidDataException>();
  }
}
