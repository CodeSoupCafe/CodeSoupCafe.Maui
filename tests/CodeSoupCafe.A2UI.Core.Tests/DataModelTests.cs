using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Data;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class DataModelTests
{
  [Theory]
  [InlineData("", new string[0])]
  [InlineData("/", new string[0])]
  [InlineData("/a/b", new[] { "a", "b" })]
  [InlineData("/a~1b/c~0d", new[] { "a/b", "c~d" })]
  public void Parse_UnescapesTokens(string pointer, string[] tokens)
  {
    JsonPointer.Parse(pointer).Should().Equal(tokens);
  }

  [Fact]
  public void Parse_RejectsARelativePointer()
  {
    var parse = () => JsonPointer.Parse("a/b");

    parse.Should().Throw<A2UIProtocolException>();
  }

  [Fact]
  public void Set_CreatesMissingParents()
  {
    var model = new DataModel();

    model.Set("/user/profile/name", "Jane");

    model.Get("/user/profile/name")!.GetValue<string>().Should().Be("Jane");
  }

  [Fact]
  public void Set_NullRemovesTheKey()
  {
    var model = new DataModel();
    model.Set("/user/tempData", "x");
    model.Set("/user/keep", 1);

    model.Set("/user/tempData", null);

    model.Get("/user/tempData").Should().BeNull();
    model.Get("/user/keep")!.GetValue<int>().Should().Be(1);
  }

  [Fact]
  public void Set_RootReplacesTheDocument()
  {
    var model = new DataModel();
    model.Set("/old", 1);

    model.Set("/", new JsonObject { ["fresh"] = true });

    model.Get("/old").Should().BeNull();
    model.Get("/fresh")!.GetValue<bool>().Should().BeTrue();
  }

  [Fact]
  public void Set_ArrayIndexAndAppend()
  {
    var model = new DataModel();
    model.Set("/items", new JsonArray("a", "b"));

    model.Set("/items/1", "B");
    model.Set("/items/-", "c");
    model.Set("/items/0", null);

    JsonNode.DeepEquals(model.Get("/items"), new JsonArray("B", "c")).Should().BeTrue();
  }

  [Fact]
  public void Set_ThroughAStringFailsAndKeepsTheString()
  {
    var model = new DataModel();
    model.Set("/user", "Jane");

    var set = () => model.Set("/user/name", "x");

    set.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
    model.Get("/user")!.GetValue<string>().Should().Be("Jane");
  }

  [Fact]
  public void Get_ReturnsACopy()
  {
    var model = new DataModel();
    model.Set("/user", new JsonObject { ["name"] = "A" });

    ((JsonObject)model.Get("/user")!)["name"] = "changed";

    model.Get("/user/name")!.GetValue<string>().Should().Be("A");
  }

  [Fact]
  public void Subscribe_NotifiesOnlyRelatedPaths()
  {
    var model = new DataModel();
    var name = new List<string>();
    var user = new List<string>();
    var other = new List<string>();
    model.Subscribe("/user/name", name.Add);
    model.Subscribe("/user", user.Add);
    model.Subscribe("/settings/theme", other.Add);

    model.Set("/user/name", "A");
    model.Set("/user", new JsonObject());

    name.Should().Equal("/user/name", "/user");
    user.Should().Equal("/user/name", "/user");
    other.Should().BeEmpty();
  }

  [Fact]
  public void Subscribe_DisposeStopsNotifications()
  {
    var model = new DataModel();
    var seen = new List<string>();
    var subscription = model.Subscribe("/a", seen.Add);

    subscription.Dispose();
    model.Set("/a", 1);

    seen.Should().BeEmpty();
  }
}
