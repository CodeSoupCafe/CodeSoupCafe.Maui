using System.Collections.Specialized;
using CodeSoupCafe.Maui.Collections;

namespace CodeSoupCafe.Maui.Tests.Collections;

// Ported from free-friend; AddRange and contiguous runs now send one notice each.
public class ObservableRangeCollectionTests
{
  private static ObservableRangeCollection<string> CollectionOf(params string[] items)
  {
    var collection = new ObservableRangeCollection<string>();
    collection.AddRange(items);
    return collection;
  }

  private static List<NotifyCollectionChangedEventArgs> RecordEvents<T>(ObservableRangeCollection<T> collection)
  {
    var recorded = new List<NotifyCollectionChangedEventArgs>();
    collection.CollectionChanged += (_, e) => recorded.Add(e);
    return recorded;
  }

  // Replays each notice on a copy and checks the copy equals the collection at that moment.
  private static List<string> RecordInconsistencies(ObservableRangeCollection<string> collection)
  {
    var shadow = collection.ToList();
    var problems = new List<string>();
    collection.CollectionChanged += (_, e) =>
    {
      switch (e.Action)
      {
        case NotifyCollectionChangedAction.Add:
          shadow.InsertRange(e.NewStartingIndex, e.NewItems!.Cast<string>());
          break;
        case NotifyCollectionChangedAction.Remove:
          shadow.RemoveRange(e.OldStartingIndex, e.OldItems!.Count);
          break;
        case NotifyCollectionChangedAction.Move:
          shadow.RemoveAt(e.OldStartingIndex);
          shadow.Insert(e.NewStartingIndex, (string)e.NewItems![0]!);
          break;
        case NotifyCollectionChangedAction.Replace:
          shadow[e.NewStartingIndex] = (string)e.NewItems![0]!;
          break;
        case NotifyCollectionChangedAction.Reset:
          shadow = collection.ToList();
          break;
      }

      if (!shadow.SequenceEqual(collection))
      {
        problems.Add($"{e.Action}: notice gives [{string.Join(",", shadow)}], collection holds [{string.Join(",", collection)}]");
      }
    };
    return problems;
  }

  [Fact]
  public void ReplaceRange_IdenticalTarget_EmitsNoEvents()
  {
    var collection = CollectionOf("a", "b", "c");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "b", "c"]);

    recorded.Should().BeEmpty();
    collection.Should().Equal("a", "b", "c");
  }

  [Fact]
  public void ReplaceRange_SubsetTarget_EmitsOnlyRemoveWithCorrectOldStartingIndex()
  {
    var collection = CollectionOf("a", "b", "c", "d");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "c"]);

    recorded.Should().AllSatisfy(e => e.Action.Should().Be(NotifyCollectionChangedAction.Remove));
    recorded.Select(e => e.OldStartingIndex).Should().Equal(3, 1);
    collection.Should().Equal("a", "c");
  }

  [Fact]
  public void ReplaceRange_SupersetTarget_EmitsOnlyAddWithCorrectNewStartingIndex()
  {
    var collection = CollectionOf("a", "c");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "b", "c", "d"]);

    recorded.Should().AllSatisfy(e => e.Action.Should().Be(NotifyCollectionChangedAction.Add));
    recorded.Select(e => e.NewStartingIndex).Should().Equal(1, 3);
    collection.Should().Equal("a", "b", "c", "d");
  }

  [Fact]
  public void ReplaceRange_ContiguousNewItems_EmitsOneAddForTheRun()
  {
    var collection = CollectionOf("a", "d");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "b", "c", "d"]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Add);
    recorded[0].NewStartingIndex.Should().Be(1);
    recorded[0].NewItems!.Cast<string>().Should().Equal("b", "c");
  }

  [Fact]
  public void ReplaceRange_ContiguousRemovedItems_EmitsOneRemoveForTheRun()
  {
    var collection = CollectionOf("a", "b", "c", "d");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "d"]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Remove);
    recorded[0].OldStartingIndex.Should().Be(1);
    recorded[0].OldItems!.Cast<string>().Should().Equal("b", "c");
  }

  [Fact]
  public void ReplaceRange_ReorderedSameSet_EmitsOnlyMoveNoAddOrRemove()
  {
    var collection = CollectionOf("a", "b", "c");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["c", "a", "b"]);

    recorded.Should().NotBeEmpty();
    recorded.Should().AllSatisfy(e => e.Action.Should().Be(NotifyCollectionChangedAction.Move));
    collection.Should().Equal("c", "a", "b");
  }

  [Fact]
  public void ReplaceRange_EmptyToPopulated_EmitsSingleReset()
  {
    var collection = new ObservableRangeCollection<string>();
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["a", "b"]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Reset);
    collection.Should().Equal("a", "b");
  }

  [Fact]
  public void ReplaceRange_PopulatedToEmpty_EmitsSingleReset()
  {
    var collection = CollectionOf("a", "b");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange([]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Reset);
    collection.Should().BeEmpty();
  }

  [Fact]
  public void ReplaceRange_DisjointSwap_EmitsSingleReset()
  {
    var collection = CollectionOf("a", "b", "c");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["x", "y", "z"]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Reset);
    collection.Should().Equal("x", "y", "z");
  }

  [Fact]
  public void ReplaceRange_MixedRemoveMoveAndInsert_ProducesExactFinalOrder()
  {
    var collection = CollectionOf("a", "b", "c", "d");
    var recorded = RecordEvents(collection);

    collection.ReplaceRange(["d", "e", "a"]);

    recorded.Should().NotBeEmpty();
    recorded.Should().AllSatisfy(e => e.Action.Should().NotBe(NotifyCollectionChangedAction.Reset));
    collection.Should().Equal("d", "e", "a");
  }

  [Theory]
  [InlineData("a,b,c,d", "d,e,a")]
  [InlineData("a,b,c,d,e,f", "x,b,y,z,e,w")]
  [InlineData("a,b,c", "c,x,y,b,z,a")]
  [InlineData("a,b,c,d,e", "e,d,c,b,a,f,g")]
  [InlineData("a,b", "a,b,c,d,e")]
  public void ReplaceRange_EveryNotice_MatchesTheCollectionAtThatMoment(string start, string target)
  {
    var collection = CollectionOf(start.Split(','));
    var problems = RecordInconsistencies(collection);

    collection.ReplaceRange(target.Split(','));

    problems.Should().BeEmpty();
    collection.Should().Equal(target.Split(','));
  }

  [Fact]
  public void AddRange_EmitsOneAddWithAllItemsAndTheStartIndex()
  {
    var collection = CollectionOf("a");
    var recorded = RecordEvents(collection);
    var countAtNotice = -1;
    collection.CollectionChanged += (_, _) => countAtNotice = collection.Count;

    collection.AddRange(["b", "c"]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Add);
    recorded[0].NewStartingIndex.Should().Be(1);
    recorded[0].NewItems!.Cast<string>().Should().Equal("b", "c");
    countAtNotice.Should().Be(3);
    collection.Should().Equal("a", "b", "c");
  }

  [Fact]
  public void RemoveRange_SeparateItems_EmitsOneRemovePerRunInDescendingIndexOrder()
  {
    var collection = CollectionOf("a", "b", "c", "d");
    var recorded = RecordEvents(collection);

    collection.RemoveRange(["b", "d"]);

    recorded.Should().HaveCount(2);
    recorded.Should().AllSatisfy(e => e.Action.Should().Be(NotifyCollectionChangedAction.Remove));
    recorded.Select(e => e.OldStartingIndex).Should().Equal(3, 1);
    collection.Should().Equal("a", "c");
  }

  [Fact]
  public void RemoveRange_EveryNotice_MatchesTheCollectionAtThatMoment()
  {
    var collection = CollectionOf("a", "b", "c", "d", "e", "f");
    var problems = RecordInconsistencies(collection);

    collection.RemoveRange(["b", "c", "e", "f"]);

    problems.Should().BeEmpty();
    collection.Should().Equal("a", "d");
  }

  [Fact]
  public void AddRange_EmptyList_EmitsNoEvents()
  {
    var collection = CollectionOf("a");
    var recorded = RecordEvents(collection);

    collection.AddRange([]);

    recorded.Should().BeEmpty();
    collection.Should().Equal("a");
  }

  [Fact]
  public void RemoveRange_NoMatches_EmitsNoEvents()
  {
    var collection = CollectionOf("a", "b");
    var recorded = RecordEvents(collection);

    collection.RemoveRange(["z"]);

    recorded.Should().BeEmpty();
    collection.Should().Equal("a", "b");
  }

  [Fact]
  public void ReplaceRange_ReferenceTypeWithDefaultComparer_UsesReferenceEquality()
  {
    var itemA = new object();
    var itemB = new object();
    var collection = new ObservableRangeCollection<object>();
    collection.AddRange([itemA]);
    var recorded = RecordEvents(collection);

    collection.ReplaceRange([itemB]);

    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Reset);
    collection.Should().ContainSingle().Which.Should().BeSameAs(itemB);
  }

  private sealed class Row(int id)
  {
    public int Id { get; } = id;
  }

  private static ObservableRangeCollection<Row> RowCollection() => new(new KeyEqualityComparer<Row, int>(row => row.Id));

  [Fact]
  public void ReplaceRange_SameIdsWithNewInstances_HoldsTheTargetInstances()
  {
    var shownFirst = new Row(1);
    var second = new Row(2);
    var collection = RowCollection();
    collection.AddRange([shownFirst, second]);
    var recorded = RecordEvents(collection);
    var loadedLater = new Row(1);

    collection.ReplaceRange([loadedLater, second]);

    collection[0].Should().BeSameAs(loadedLater);
    collection[1].Should().BeSameAs(second);
    recorded.Should().ContainSingle();
    recorded[0].Action.Should().Be(NotifyCollectionChangedAction.Replace);
    recorded[0].NewStartingIndex.Should().Be(0);
  }

  [Fact]
  public void ReplaceRange_MovedRowWithNewInstance_HoldsTheTargetInstance()
  {
    var first = new Row(1);
    var shownSecond = new Row(2);
    var collection = RowCollection();
    collection.AddRange([first, shownSecond]);
    var recorded = RecordEvents(collection);
    var loadedLater = new Row(2);

    collection.ReplaceRange([loadedLater, first]);

    collection[0].Should().BeSameAs(loadedLater);
    collection[1].Should().BeSameAs(first);
    recorded.Select(e => e.Action).Should().Equal(NotifyCollectionChangedAction.Move, NotifyCollectionChangedAction.Replace);
    recorded[0].NewItems![0].Should().BeSameAs(shownSecond, "the Move notice describes the row the list holds at that moment");
    recorded[1].NewItems![0].Should().BeSameAs(loadedLater);
  }

  // Equal by value, like a model that overrides Equals.
  private sealed record ValueRow(int Id, string Title);

  [Fact]
  public void ReplaceRange_TypeThatOverridesEquals_StillHoldsTheNewInstance()
  {
    var shown = new ValueRow(1, "same");
    var collection = new ObservableRangeCollection<ValueRow>(new KeyEqualityComparer<ValueRow, int>(row => row.Id));
    collection.AddRange([shown]);
    var recorded = RecordEvents(collection);
    var loadedLater = new ValueRow(1, "same");

    collection.ReplaceRange([loadedLater]);

    collection[0].Should().BeSameAs(loadedLater);
    recorded.Should().ContainSingle().Which.Action.Should().Be(NotifyCollectionChangedAction.Replace);
  }

  [Fact]
  public void ReplaceRange_TargetWithDuplicateKeys_Throws()
  {
    var collection = RowCollection();
    collection.AddRange([new Row(1), new Row(2)]);

    var act = () => collection.ReplaceRange([new Row(1), new Row(1)]);

    act.Should().Throw<ArgumentException>();
  }

  [Fact]
  public void ReplaceRange_SameInstances_EmitsNoEvents()
  {
    var first = new Row(1);
    var second = new Row(2);
    var collection = RowCollection();
    collection.AddRange([first, second]);
    var recorded = RecordEvents(collection);

    collection.ReplaceRange([first, second]);

    recorded.Should().BeEmpty("rows that already hold the target instance keep their views");
  }
}
