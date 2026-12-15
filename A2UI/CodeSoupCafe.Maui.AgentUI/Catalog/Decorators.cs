namespace CodeSoupCafe.Maui.AgentUI.Catalog;

using System.Globalization;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;
using CodeSoupCafe.Maui.AgentUI.Hosting;
using CodeSoupCafe.Maui.Controls;
using CodeSoupCafe.Maui.Infrastructure.Resources;
using Microsoft.Extensions.Logging;

/// <summary>A view whose accessible element is a child, such as the Entry of a text field.</summary>
public interface IAccessibilityTargetView
{
  View AccessibilityTarget { get; }
}

/// <summary>Maps @accessibility (label, description, live, hidden) to MAUI semantics after the adapter runs, so explicit values override inferred ones.</summary>
public sealed class AccessibilityDecorator(IComponentAdapter inner, Action<string>? announce = null) : IComponentAdapter
{
  private const string LabelProperty = "label";
  private const string DescriptionProperty = "description";
  private const string LiveProperty = "live";
  private const string HiddenProperty = "hidden";
  private const string LiveOff = "off";

  // What this decorator wrote last, so a value the agent removes is cleared but an adapter's inferred value is kept.
  private static readonly BindableProperty AppliedLabelProperty = BindableProperty.CreateAttached("A2UIAppliedLabel", typeof(string), typeof(AccessibilityDecorator), null);
  private static readonly BindableProperty AppliedHintProperty = BindableProperty.CreateAttached("A2UIAppliedHint", typeof(string), typeof(AccessibilityDecorator), null);
  private static readonly BindableProperty AnnouncedTextProperty = BindableProperty.CreateAttached("A2UIAnnouncedText", typeof(string), typeof(AccessibilityDecorator), null);

  private readonly Action<string> announcer = announce ?? (text => SemanticScreenReader.Default.Announce(text));

  public string ComponentName => inner.ComponentName;

  public JsonObject Schema => inner.Schema;

  /// <summary>The text a screen reader would read for a view: a label's text or its formatted spans. A MarkdownLabel makes its spans later, so its Markdown gives the text.</summary>
  public static string? TextOf(View? view) =>
    view switch
    {
      MarkdownLabel { MarkdownText: { Length: > 0 } markdown } => MarkdownFormatter.HasMarkers(markdown) ? MarkdownFormatter.PlainText(markdown) : markdown,
      Label { FormattedText: { Spans.Count: > 0 } formatted } => string.Concat(formatted.Spans.Select(span => span.Text)),
      Label label => label.Text,
      _ => null,
    };

  public View Create(ComponentContext context)
  {
    var view = inner.Create(context);
    Apply(view, context, isFirst: true);
    return view;
  }

  public void Update(View view, ComponentContext context)
  {
    inner.Update(view, context);
    Apply(view, context, isFirst: false);
  }

  private void Apply(View view, ComponentContext context, bool isFirst)
  {
    var target = view is IAccessibilityTargetView targeted ? targeted.AccessibilityTarget : view;
    var attributes = context.Node[A2UIConstants.AccessibilityProperty] as JsonObject;
    var label = context.ResolveString(attributes?[LabelProperty]);
    var hint = context.ResolveString(attributes?[DescriptionProperty]);

    // An editable view on a read-only surface says so after its value; the agent's hint stays in front.
    if (view is IEditableView && context.Surface.IsReadOnly)
    {
      hint = string.IsNullOrWhiteSpace(hint) ? GlobalStrings.ReadOnly : string.Format(CultureInfo.CurrentCulture, GlobalStrings.ReadOnlyWithHintFormat, hint);
    }

    SetApplied(target, SemanticProperties.DescriptionProperty, AppliedLabelProperty, label);
    SetApplied(target, SemanticProperties.HintProperty, AppliedHintProperty, hint);

    // Only hidden true touches the tree flags, so layouts keep the platform default and never become focus stops.
    var isHidden = attributes?[HiddenProperty] is { } hidden && DynamicValueResolver.ToBoolean(context.Resolve(hidden));
    if (isHidden)
    {
      AutomationProperties.SetIsInAccessibleTree(view, false);
      AutomationProperties.SetExcludedWithChildren(view, true);
    }
    else
    {
      view.ClearValue(AutomationProperties.IsInAccessibleTreeProperty);
      view.ClearValue(AutomationProperties.ExcludedWithChildrenProperty);
    }

    // aria-live announces changes, not the first render.
    var live = DynamicValueResolver.ToText(attributes?[LiveProperty]) ?? LiveOff;
    var spoken = SemanticProperties.GetDescription(target) ?? TextOf(view);
    var previous = (string?)view.GetValue(AnnouncedTextProperty);
    view.SetValue(AnnouncedTextProperty, spoken);
    if (!isFirst && live != LiveOff && !isHidden && !string.IsNullOrEmpty(spoken) && spoken != previous)
    {
      announcer(spoken);
    }
  }

  private static void SetApplied(BindableObject target, BindableProperty semantic, BindableProperty applied, string? value)
  {
    var lastApplied = (string?)target.GetValue(applied);
    if (value is not null)
    {
      target.SetValue(semantic, value);
    }
    else if (lastApplied is not null && Equals(target.GetValue(semantic), lastApplied))
    {
      target.ClearValue(semantic);
    }

    target.SetValue(applied, value);
  }
}

/// <summary>Logs each create and update with ILogger. The renderer already logs and reports a failure.</summary>
public sealed class DiagnosticsDecorator(IComponentAdapter inner, ILogger logger) : IComponentAdapter
{
  public string ComponentName => inner.ComponentName;

  public JsonObject Schema => inner.Schema;

  public View Create(ComponentContext context)
  {
    logger.LogDebug("[A2UI] Create {Component} {ComponentId} on {SurfaceId}", ComponentName, context.Node.Id, context.Surface.SurfaceId);
    return inner.Create(context);
  }

  public void Update(View view, ComponentContext context)
  {
    logger.LogDebug("[A2UI] Update {Component} {ComponentId} on {SurfaceId}", ComponentName, context.Node.Id, context.Surface.SurfaceId);
    inner.Update(view, context);
  }
}
