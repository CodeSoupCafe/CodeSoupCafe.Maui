namespace CodeSoupCafe.Maui.AgentUI.Hosting;

using CodeSoupCafe.A2UI.Core.Surfaces;
using CodeSoupCafe.Maui.AgentUI.Catalog.Basic;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Shapes;

/// <summary>Shows one surface of a session (Facade). Many views can show the same surface id; each has its own view tree over the one shared state.</summary>
public class A2UISurfaceView : ContentView
{
  public static readonly BindableProperty SessionProperty = BindableProperty.Create(
    nameof(Session),
    typeof(A2UISession),
    typeof(A2UISurfaceView),
    propertyChanged: (bindable, _, _) => ((A2UISurfaceView)bindable).Attach());

  public static readonly BindableProperty SurfaceIdProperty = BindableProperty.Create(
    nameof(SurfaceId),
    typeof(string),
    typeof(A2UISurfaceView),
    propertyChanged: (bindable, _, _) => ((A2UISurfaceView)bindable).Attach());

  private A2UISession? subscribedSession;
  private string? attachedSurfaceId;
  private IDispatcher? mainDispatcher;
  private SurfaceRenderer? renderer;

  public A2UISession? Session
  {
    get => (A2UISession?)GetValue(SessionProperty);
    set => SetValue(SessionProperty, value);
  }

  public string? SurfaceId
  {
    get => (string?)GetValue(SurfaceIdProperty);
    set => SetValue(SurfaceIdProperty, value);
  }

  // A view off screen keeps no subscriptions; it builds again when it comes back.
  protected override void OnHandlerChanged()
  {
    base.OnHandlerChanged();
    if (Handler is null)
    {
      Detach();
    }
    else
    {
      Attach();
    }
  }

  // Runs on the main thread. The id and the dispatcher are kept, so the store events never read a bindable property off that thread.
  private void Attach()
  {
    Detach();
    if (Handler is null || Session is not { } session || SurfaceId is not { Length: > 0 } surfaceId)
    {
      return;
    }

    subscribedSession = session;
    attachedSurfaceId = surfaceId;
    mainDispatcher = Dispatcher;
    session.Processor.Surfaces.SurfaceCreated += OnSurfaceCreated;
    session.Processor.Surfaces.SurfaceDeleted += OnSurfaceDeleted;
    if (session.Processor.Surfaces.TryGet(surfaceId, out var surface))
    {
      StartRenderer(surface);
    }
  }

  private void Detach()
  {
    if (subscribedSession is { } session)
    {
      session.Processor.Surfaces.SurfaceCreated -= OnSurfaceCreated;
      session.Processor.Surfaces.SurfaceDeleted -= OnSurfaceDeleted;
      subscribedSession = null;
    }

    attachedSurfaceId = null;
    StopRenderer();
  }

  private void OnSurfaceCreated(object? sender, Surface surface)
  {
    if (surface.SurfaceId == attachedSurfaceId)
    {
      RunOnMainThread(() => StartRenderer(surface));
    }
  }

  private void OnSurfaceDeleted(object? sender, Surface surface)
  {
    if (surface.SurfaceId == attachedSurfaceId)
    {
      RunOnMainThread(StopRenderer);
    }
  }

  private void StartRenderer(Surface surface)
  {
    if (subscribedSession is not { } session || surface.SurfaceId != attachedSurfaceId)
    {
      return;
    }

    StopRenderer();
    var started = new SurfaceRenderer(session, surface, mainDispatcher, session.LoggerFactory.CreateLogger<SurfaceRenderer>());
    started.RootChanged += OnRootChanged;
    renderer = started;
    Content = started.RootView;
  }

  private void StopRenderer()
  {
    if (renderer is { } stopped)
    {
      stopped.RootChanged -= OnRootChanged;
      stopped.Dispose();
      renderer = null;
    }

    Content = null;
  }

  private void OnRootChanged(object? sender, EventArgs e)
  {
    if (ReferenceEquals(sender, renderer))
    {
      Content = renderer?.RootView;
    }
  }

  private void RunOnMainThread(Action action)
  {
    if (mainDispatcher is { } dispatcher)
    {
      dispatcher.Dispatch(action);
    }
    else
    {
      action();
    }
  }
}

/// <summary>The grey bar that stands in for a component that has not arrived, or that the catalog cannot draw.</summary>
public static class PlaceholderView
{
  private const double Height = 16;
  private const double CornerRadius = 4;

  public static View Create()
  {
    var placeholder = new Border
    {
      HeightRequest = Height,
      StrokeThickness = 0,
      StrokeShape = new RoundRectangle { CornerRadius = CornerRadius },
    };
    placeholder.SetAppThemeColor(VisualElement.BackgroundColorProperty, BasicTheme.PlaceholderLight, BasicTheme.PlaceholderDark);
    return placeholder;
  }
}
