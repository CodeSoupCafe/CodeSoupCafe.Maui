using System.Globalization;
using CodeSoupCafe.Maui.Models;
using CodeSoupCafe.Maui.ViewModels;
using FluentAssertions;

namespace CodeSoupCafe.Maui.Tests.ViewModels;

public class ItemGalleryViewModelFastScrollTests
{
  private sealed record TestItem(Guid Id, string Title, DateTimeOffset DateCreated, DateTimeOffset DateUpdated) : ISortable;

  private static TestItem ItemOf(string title, int createdDay) =>
    new(Guid.NewGuid(), title, new DateTimeOffset(2026, 3, createdDay, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 4, createdDay, 12, 0, 0, TimeSpan.Zero));

  private static readonly TestItem[] Items = [ItemOf("banana", 2), ItemOf("Apple", 3), ItemOf("cherry", 1)];

  [Fact]
  public void ATitleSortGivesOneLetterKeyPerRowInRowOrder()
  {
    using var viewModel = new ItemGalleryViewModel();
    viewModel.SetItemsSource(Items);

    viewModel.SortOrderValue = SortOrder.Ascending;
    viewModel.SortPropertyValue = SortProperty.Title;

    viewModel.FastScrollIndex.Count.Should().Be(viewModel.Items.Count);
    Enumerable.Range(0, 3).Select(viewModel.FastScrollIndex.KeyAt).Should().Equal("A", "B", "C");
  }

  [Fact]
  public void ADateSortGivesTheLocalDayOfEachRow()
  {
    using var viewModel = new ItemGalleryViewModel();
    viewModel.SetItemsSource(Items);

    viewModel.SortOrderValue = SortOrder.Ascending;
    viewModel.SortPropertyValue = SortProperty.DateCreated;

    var expected = viewModel.Items
      .Select(item => item.DateCreated.ToLocalTime().ToString(ItemGalleryViewModel.FastScrollDayFormat, CultureInfo.CurrentCulture));
    Enumerable.Range(0, 3).Select(viewModel.FastScrollIndex.KeyAt).Should().Equal(expected);
    viewModel.Items.Select(item => item.Title).Should().Equal("cherry", "banana", "Apple");
  }
}
