namespace AgentUI.Sample;

using AgentUI.Sample.Chat;
using AgentUI.Sample.Planner;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public partial class App : Application
{
	private string? pendingRoute;

	public App()
	{
		InitializeComponent();
		ThemePreference.Restore(this);
	}

	/// <summary>Opens a chat deep link on the main thread. A link that comes before the shell loads waits for it.</summary>
	public void OpenLink(string link)
	{
		if (ChatLink.ShellRouteOf(link) is not { } route)
		{
			Logger()?.LogWarning("[Chat] The link {Link} is not a chat link", link);
			return;
		}

		MainThread.BeginInvokeOnMainThread(() =>
		{
			if (Windows.FirstOrDefault()?.Page is Shell { IsLoaded: true } shell)
			{
				_ = GoToAsync(shell, route);
			}
			else
			{
				pendingRoute = route;
			}
		});
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var shell = new AppShell();
		shell.Loaded += OnShellLoaded;

		// On a desktop the chat link comes as a start argument (AgentUI.Sample.exe agentui-sample://chat/tasks), as the Windows UI test starts it.
		foreach (var argument in Environment.GetCommandLineArgs().Skip(1).Where(argument => ChatLink.ShellRouteOf(argument) is not null))
		{
			OpenLink(argument);
		}

		return new Window(shell);
	}

	private void OnShellLoaded(object? sender, EventArgs e)
	{
		if (sender is Shell shell && pendingRoute is { } route)
		{
			pendingRoute = null;
			_ = GoToAsync(shell, route);
		}
	}

	private async Task GoToAsync(Shell shell, string route)
	{
		try
		{
			await shell.GoToAsync(route);
		}
		catch (Exception exception)
		{
			Logger()?.LogError(exception, "[Chat] The shell could not open {Route}", route);
		}
	}

	private static ILogger? Logger() => IPlatformApplication.Current?.Services.GetService<ILogger<App>>();
}
