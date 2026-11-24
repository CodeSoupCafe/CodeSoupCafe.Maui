namespace CodeSoupCafe.Maui.AgentUI.Catalog;

using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Catalogs;
using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Hosting;

/// <summary>Draws one catalog component with a MAUI view (Adapter). One instance serves every component of its name, so it keeps no per-view state.</summary>
public interface IComponentAdapter
{
  /// <summary>The catalog component name, such as "Text".</summary>
  string ComponentName { get; }

  /// <summary>The component's JSON schema for the catalog definition.</summary>
  JsonObject Schema { get; }

  View Create(ComponentContext context);

  /// <summary>Applies the current node and data to a view that Create made.</summary>
  void Update(View view, ComponentContext context);
}

/// <summary>A typed adapter. Create builds the view once, then Update fills it, so the two never drift.</summary>
public abstract class ComponentAdapter<TView> : IComponentAdapter
  where TView : View
{
  public abstract string ComponentName { get; }

  /// <summary>An adapter for a basic component name keeps the basic contract. An app component must override this.</summary>
  public virtual JsonObject Schema =>
    BasicCatalogDocument.ComponentNames.Contains(ComponentName)
      ? BasicCatalogDocument.ComponentDefinition(ComponentName)
      : throw new InvalidOperationException($"The adapter for '{ComponentName}' is not a basic component, so it must override Schema.");

  public View Create(ComponentContext context)
  {
    var view = CreateView(context);
    UpdateView(view, context);
    return view;
  }

  public void Update(View view, ComponentContext context) => UpdateView((TView)view, context);

  /// <summary>Builds the view and hooks its events. Handlers read the context when they run, so they see the latest node.</summary>
  protected abstract TView CreateView(ComponentContext context);

  protected abstract void UpdateView(TView view, ComponentContext context);
}

/// <summary>A view that the user can activate, such as a button. A Modal opens on Activated.</summary>
public interface IActivatableView
{
  event EventHandler? Activated;
}

/// <summary>A view that shows the result of its component's @checks. The renderer calls it after every create and update.</summary>
public interface ICheckableView
{
  void ShowChecks(CheckOutcome outcome);
}

/// <summary>A view the user can edit. The renderer calls ShowReadOnly after every create and update; a read-only view keeps its value and takes no input.</summary>
public interface IEditableView
{
  void ShowReadOnly(bool isReadOnly);
}

/// <summary>A view that shows the save state of the user's edit under its control. The renderer calls it after every create and update.</summary>
public interface ISaveStateView
{
  void ShowSaveState(SurfaceSaveState state);
}

/// <summary>Component name to adapter, per catalog. A later registration for the same name replaces the earlier one.</summary>
public interface IComponentAdapterRegistry
{
  IComponentAdapterRegistry Register(string catalogId, IComponentAdapter adapter);

  /// <summary>Wraps every adapter, now and later. Decorators apply in the order they are added, each around the one before.</summary>
  IComponentAdapterRegistry AddDecorator(Func<IComponentAdapter, IComponentAdapter> decorate);

  /// <summary>The adapter with its decorators.</summary>
  bool TryGet(string catalogId, string componentName, out IComponentAdapter adapter);

  /// <summary>Every registration with its decorators, for the catalog schema and the capabilities payload.</summary>
  IReadOnlyList<(string CatalogId, IComponentAdapter Adapter)> Registered { get; }
}

/// <summary>The registry. AccessibilityDecorator always wraps the adapter first, because the spec makes @accessibility a must.</summary>
public sealed class ComponentAdapterRegistry : IComponentAdapterRegistry
{
  private readonly object sync = new();
  private readonly Dictionary<(string CatalogId, string ComponentName), IComponentAdapter> adapters = [];
  private readonly ConcurrentDictionary<(string CatalogId, string ComponentName), IComponentAdapter> decorated = new();
  private readonly List<Func<IComponentAdapter, IComponentAdapter>> decorators;

  /// <summary>The announcer speaks live-region changes; the default is the MAUI screen reader.</summary>
  public ComponentAdapterRegistry(Action<string>? announce = null) => decorators = [adapter => new AccessibilityDecorator(adapter, announce)];

  public IReadOnlyList<(string CatalogId, IComponentAdapter Adapter)> Registered =>
    decorated.Select(entry => (entry.Key.CatalogId, entry.Value)).ToArray();

  public IComponentAdapterRegistry Register(string catalogId, IComponentAdapter adapter)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(catalogId);
    ArgumentNullException.ThrowIfNull(adapter);
    lock (sync)
    {
      adapters[(catalogId, adapter.ComponentName)] = adapter;
      decorated[(catalogId, adapter.ComponentName)] = Decorate(adapter);
    }

    return this;
  }

  public IComponentAdapterRegistry AddDecorator(Func<IComponentAdapter, IComponentAdapter> decorate)
  {
    ArgumentNullException.ThrowIfNull(decorate);
    lock (sync)
    {
      decorators.Add(decorate);
      foreach (var (key, adapter) in adapters)
      {
        decorated[key] = Decorate(adapter);
      }
    }

    return this;
  }

  public bool TryGet(string catalogId, string componentName, out IComponentAdapter adapter) =>
    decorated.TryGetValue((catalogId, componentName), out adapter!);

  private IComponentAdapter Decorate(IComponentAdapter adapter) =>
    decorators.Aggregate(adapter, (inner, decorate) => decorate(inner));
}
