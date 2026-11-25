namespace CodeSoupCafe.Maui.Platforms.Android;

using AndroidX.RecyclerView.Widget;
using global::Android.Content;
using global::Android.Widget;
using Microsoft.Maui.Controls.Handlers.Items;
using AndroidRect = global::Android.Graphics.Rect;
using AndroidView = global::Android.Views.View;

/// <summary>A CollectionView list that holds its position while the user selects text in a row. An app opts in with UseSelectableTextLists.</summary>
public class SelectableTextCollectionViewHandler : CollectionViewHandler
{
  protected override RecyclerView CreatePlatformView() =>
    new SelectableTextRecyclerView(Context, GetItemsLayout, CreateAdapter);
}

/// <summary>The CollectionView list with <see cref="SelectableTextLinearLayoutManager"/> for a linear layout. A grid keeps the MAUI layout manager.</summary>
public class SelectableTextRecyclerView(
  Context context,
  Func<IItemsLayout> getItemsLayout,
  Func<GroupableItemsViewAdapter<ReorderableItemsView, IGroupableItemsViewSource>> getAdapter)
  : MauiRecyclerView<ReorderableItemsView, GroupableItemsViewAdapter<ReorderableItemsView, IGroupableItemsViewSource>, IGroupableItemsViewSource>(context, getItemsLayout, getAdapter)
{
  protected override LayoutManager SelectLayoutManager(IItemsLayout layoutSpecification) =>
    layoutSpecification is LinearItemsLayout linearItemsLayout
      ? new SelectableTextLinearLayoutManager(
        Context,
        linearItemsLayout.Orientation == ItemsLayoutOrientation.Horizontal ? LinearLayoutManager.Horizontal : LinearLayoutManager.Vertical)
      : base.SelectLayoutManager(layoutSpecification);
}

/// <summary>Refuses the scroll that a focused selectable TextView asks for. In touch mode a finger set that focus, so the text is already on screen.</summary>
public class SelectableTextLinearLayoutManager(Context? context, int orientation) : LinearLayoutManager(context, orientation, false)
{
  // True tells the list to skip its scroll to the newly focused child.
  public override bool OnRequestChildFocus(RecyclerView parent, RecyclerView.State state, AndroidView child, AndroidView? focused) =>
    IsSelectableTextInTouchMode(parent, focused) || base.OnRequestChildFocus(parent, state, child, focused);

  // The cursor line of a focused selectable TextView arrives here. The row knows its focus before the list does, so the row answers.
  public override bool RequestChildRectangleOnScreen(RecyclerView parent, AndroidView child, AndroidRect rectangle, bool immediate, bool focusedChildVisible) =>
    !IsSelectableTextInTouchMode(parent, child.FindFocus())
    && base.RequestChildRectangleOnScreen(parent, child, rectangle, immediate, focusedChildVisible);

  // An editable text box is not selectable text, so it keeps the scroll that follows its cursor.
  private static bool IsSelectableTextInTouchMode(RecyclerView parent, AndroidView? focused) =>
    parent.IsInTouchMode && focused is TextView { IsTextSelectable: true };
}
