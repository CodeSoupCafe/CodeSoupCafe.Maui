using AgentUI.Sample.Chat;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace AgentUI.Sample;

// Spec 019: agentui-sample://chat/<scenario id> opens the chat page on that scenario, with no flyout taps.
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable }, DataScheme = ChatLink.Scheme, DataHost = ChatLink.Host)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		OpenLink(Intent);
	}

	protected override void OnNewIntent(Intent? intent)
	{
		base.OnNewIntent(intent);
		OpenLink(intent);
	}

	private static void OpenLink(Intent? intent)
	{
		if (intent?.Action == Intent.ActionView && intent.Data?.ToString() is { } link && Microsoft.Maui.Controls.Application.Current is App app)
		{
			app.OpenLink(link);
		}
	}
}
