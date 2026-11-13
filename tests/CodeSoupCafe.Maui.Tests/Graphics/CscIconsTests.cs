using System.Reflection;
using CodeSoupCafe.Maui.Graphics;

namespace CodeSoupCafe.Maui.Tests.Graphics;

public class CscIconsTests
{
  public static TheoryData<string> AllIcons()
  {
    var data = new TheoryData<string>();

    foreach (var field in typeof(CscIcons).GetFields(BindingFlags.Public | BindingFlags.Static)
      .Where(x => x.IsLiteral && x.Name != nameof(CscIcons.Scheme)))
      data.Add((string)field.GetRawConstantValue()!);

    return data;
  }

  [Theory]
  [MemberData(nameof(AllIcons))]
  public void EveryIcon_IsEmbeddedAndParses(string icon)
  {
    CscIcons.IsLibraryIcon(icon).Should().BeTrue();

    using var stream = CscIcons.Open(icon);
    using var memory = new MemoryStream();
    stream.CopyTo(memory);

    SvgPictureCache.GetOrParse(memory.ToArray()).Should().NotBeNull();
  }

  [Fact]
  public void UnknownIcon_FailsLoudly()
  {
    var open = () => CscIcons.Open(CscIcons.Scheme + "missing.svg");

    open.Should().Throw<InvalidOperationException>();
  }

  [Fact]
  public void AppPackageName_IsNotALibraryIcon()
  {
    CscIcons.IsLibraryIcon("writing_icon.svg").Should().BeFalse();
  }
}
