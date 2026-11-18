using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class InfoNotchTests
{
  private static Grid Row(double top = 0, double right = 0) => new() { Padding = new Thickness(0, top, right, 0), ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };

  [Fact]
  public void NoRow_NoMargin()
  {
    InfoNotch.CornerMarginFor(null).Should().Be(new Thickness(0));
  }

  [Fact]
  public void RowWithoutCard_CancelsOnlyRowPadding()
  {
    var row = Row(top: 12, right: 36);
    _ = new VerticalStackLayout { Padding = new Thickness(16), Children = { row } };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -36, 0));
  }

  [Fact]
  public void FirstRowInPaddedCard_ReachesCardCorner()
  {
    var row = Row(right: 20);
    _ = new Border { Padding = new Thickness(12), Content = new StackLayout { Spacing = 8, Children = { row, new Label() } } };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -32, 0));
  }

  [Fact]
  public void LowerRowInPaddedCard_ReachesRightEdgeOnly()
  {
    var row = Row(right: 20);
    _ = new Border { Padding = new Thickness(12), Content = new StackLayout { Spacing = 8, Children = { new Label(), row } } };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, 0, -32, 0));
  }

  [Fact]
  public void RowInCardWithoutPadding_KeepsRowCorner()
  {
    var row = Row(top: 12, right: 36);
    _ = new Border { Padding = new Thickness(0), Content = new VerticalStackLayout { Children = { row } } };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -36, 0));
  }

  [Fact]
  public void RowInLeftGridColumn_DoesNotReachCardRightEdge()
  {
    var row = Row(right: 20);
    var columns = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)] };
    columns.Add(row, 0, 0);
    _ = new Border { Padding = new Thickness(12), Content = columns };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -20, 0));
  }

  [Fact]
  public void UnknownContainer_CancelsOnlyRowPadding()
  {
    var row = Row(top: 4, right: 20);
    _ = new Border { Padding = new Thickness(12), Content = new ScrollView { Content = row } };

    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -4, -20, 0));
  }

  [Fact]
  public void AddedToRow_SpansEveryColumn()
  {
    var row = Row(right: 20);
    var notch = new InfoNotch();

    row.Add(notch);

    Grid.GetColumnSpan(notch).Should().Be(2);
  }
}
