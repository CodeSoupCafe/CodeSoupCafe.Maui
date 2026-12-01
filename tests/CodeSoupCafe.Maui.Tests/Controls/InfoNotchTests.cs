using CodeSoupCafe.Maui.Controls;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace CodeSoupCafe.Maui.Tests.Controls;

public class InfoNotchTests
{
  private const double OverhangMargin = -InfoNotch.TapOverhang;

  private static Grid Row(double top = 0, double right = 36) => new() { Padding = new Thickness(0, top, right, 0), ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };

  private static InfoButton ButtonOf(InfoNotch notch) => ((Grid)notch.Content).Children.OfType<InfoButton>().Single();

  [Fact]
  public void NoRow_NoMargin()
  {
    InfoNotch.StretchRowToCorner(null);
    InfoNotch.CornerMarginFor(null).Should().Be(new Thickness(0));
  }

  [Fact]
  public void FirstRowInPaddedCard_RowAndStackReachCardCorner()
  {
    var row = Row();
    var stack = new StackLayout { Spacing = 8, Children = { row, new Label() } };
    _ = new Border { Padding = new Thickness(12), Content = stack };

    InfoNotch.StretchRowToCorner(row);

    stack.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    stack.Padding.Should().Be(new Thickness(0, 12, 12, 0));
    row.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    row.Padding.Should().Be(new Thickness(0, 12, 48, 0));
    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -48, OverhangMargin));
  }

  [Fact]
  public void LowerRowInPaddedCard_ReachesRightEdgeOnly()
  {
    var row = Row();
    var stack = new StackLayout { Spacing = 8, Children = { new Label(), row } };
    _ = new Border { Padding = new Thickness(12), Content = stack };

    InfoNotch.StretchRowToCorner(row);

    stack.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    row.Margin.Should().Be(new Thickness(0, 0, -12, 0));
    row.Padding.Should().Be(new Thickness(0, 0, 48, 0));
    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, 0, -48, OverhangMargin));
  }

  [Fact]
  public void RowDirectlyInCard_ReachesCardCorner()
  {
    var row = Row();
    _ = new Border { Padding = new Thickness(10), Content = row };

    InfoNotch.StretchRowToCorner(row);

    row.Margin.Should().Be(new Thickness(0, -10, -10, 0));
    row.Padding.Should().Be(new Thickness(0, 10, 46, 0));
  }

  [Fact]
  public void FirstRowWithOwnTopMargin_KeepsItsContentInPlace()
  {
    var row = Row();
    row.Margin = new Thickness(0, 8, 0, 0);
    _ = new Border { Padding = new Thickness(12), Content = new StackLayout { Children = { row } } };

    InfoNotch.StretchRowToCorner(row);

    row.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    row.Padding.Should().Be(new Thickness(0, 20, 48, 0));
  }

  [Fact]
  public void RowInLeftGridColumn_DoesNotReachCardRightEdge()
  {
    var row = Row();
    var columns = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)] };
    columns.Add(row, 0, 0);
    _ = new Border { Padding = new Thickness(12), Content = columns };

    InfoNotch.StretchRowToCorner(row);

    columns.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    row.Margin.Should().Be(new Thickness(0, -12, 0, 0));
    row.Padding.Should().Be(new Thickness(0, 12, 36, 0));
  }

  [Fact]
  public void RowWithoutCard_StretchesNothing()
  {
    var row = Row(top: 12);
    var stack = new VerticalStackLayout { Padding = new Thickness(16), Children = { row } };

    InfoNotch.StretchRowToCorner(row);

    stack.Margin.Should().Be(new Thickness(0));
    stack.Padding.Should().Be(new Thickness(16));
    row.Margin.Should().Be(new Thickness(0));
    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -12, -36, OverhangMargin));
  }

  [Fact]
  public void UnknownContainer_StretchesNothing()
  {
    var row = Row(top: 4);
    _ = new Border { Padding = new Thickness(12), Content = new ScrollView { Content = row } };

    InfoNotch.StretchRowToCorner(row);

    row.Margin.Should().Be(new Thickness(0));
    row.Padding.Should().Be(new Thickness(0, 4, 36, 0));
    InfoNotch.CornerMarginFor(row).Should().Be(new Thickness(0, -4, -36, OverhangMargin));
  }

  [Fact]
  public void SecondPass_ChangesNothing()
  {
    var row = Row();
    var stack = new StackLayout { Children = { row, new Label() } };
    _ = new Border { Padding = new Thickness(12), Content = stack };

    InfoNotch.StretchRowToCorner(row);
    InfoNotch.StretchRowToCorner(row);

    stack.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    stack.Padding.Should().Be(new Thickness(0, 12, 12, 0));
    row.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    row.Padding.Should().Be(new Thickness(0, 12, 48, 0));
  }

  [Fact]
  public void TwoRowsInOneCard_AgreeOnTheSharedStack()
  {
    var first = Row();
    var second = Row();
    var stack = new StackLayout { Children = { first, second } };
    _ = new Border { Padding = new Thickness(12), Content = stack };

    InfoNotch.StretchRowToCorner(first);
    InfoNotch.StretchRowToCorner(second);

    stack.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    first.Margin.Should().Be(new Thickness(0, -12, -12, 0));
    second.Margin.Should().Be(new Thickness(0, 0, -12, 0));
  }

  [Fact]
  public void AddedToRow_SpansEveryColumn()
  {
    var row = Row();
    var notch = new InfoNotch();

    row.Add(notch);

    Grid.GetColumnSpan(notch).Should().Be(2);
  }

  [Fact]
  public void Button_IsMinimumTouchTargetAtCorner()
  {
    var notch = new InfoNotch();
    var button = ButtonOf(notch);

    button.WidthRequest.Should().Be(InfoButton.MinimumTapSize);
    button.HeightRequest.Should().Be(InfoButton.MinimumTapSize);
    button.HorizontalOptions.Should().Be(LayoutOptions.End);
    button.VerticalOptions.Should().Be(LayoutOptions.Start);
    notch.WidthRequest.Should().Be(InfoNotch.TapSide);
    notch.HeightRequest.Should().Be(InfoNotch.TapSide);
  }

  [Fact]
  public void Icon_StaysInTriangleCorner()
  {
    var button = ButtonOf(new InfoNotch());

    button.IconSize.Should().Be(13);
    button.Padding.Should().Be(new Thickness(31, 4, 4, 31));
  }

  [Fact]
  public void Triangle_KeepsItsSizeAtTopRight()
  {
    var corner = ((Grid)new InfoNotch().Content).Children.OfType<Microsoft.Maui.Controls.Shapes.Polygon>().Single();

    corner.WidthRequest.Should().Be(32);
    corner.HeightRequest.Should().Be(32);
    corner.HorizontalOptions.Should().Be(LayoutOptions.End);
    corner.VerticalOptions.Should().Be(LayoutOptions.Start);
  }

  [Fact]
  public void Margin_KeepsRowHeightOfTriangle()
  {
    var row = Row(top: 6);
    var margin = InfoNotch.CornerMarginFor(row);

    (InfoNotch.TapSide + margin.Top + margin.Bottom).Should().Be(InfoNotch.Side - 6);
  }
}
