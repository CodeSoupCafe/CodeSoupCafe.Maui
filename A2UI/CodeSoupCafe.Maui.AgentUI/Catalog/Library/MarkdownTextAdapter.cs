namespace CodeSoupCafe.Maui.AgentUI.Catalog.Library;

using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;

/// <summary>The basic Text drawn with MarkdownLabel and the app Markdown look. Selection is off unless the app turns it on, because a Text inside a Button or a choice row must pass its tap on.</summary>
public sealed class MarkdownTextAdapter(bool isTextSelectable = false) : ComponentAdapter<MarkdownLabel>
{
  public override string ComponentName => BasicComponent.Text;

  protected override MarkdownLabel CreateView(ComponentContext context) => new() { LineBreakMode = LineBreakMode.WordWrap, IsTextSelectable = isTextSelectable };

  protected override void UpdateView(MarkdownLabel view, ComponentContext context)
  {
    TextAdapter.ApplyVariant(view, context);
    view.MarkdownText = context.String(BasicProperty.Text) ?? string.Empty;
  }
}
