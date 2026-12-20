namespace AgentUI.Sample;

using AgentUI.Sample.Planner;
using BarcodeScanning;
using CodeSoupCafe.Maui.Hosting;
using CodeSoupCafe.Maui.Sharing;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls.Hosting;
using SQLite;

public static class MauiProgram
{
  private const string PlannerDatabaseName = "planner.db";
  private const string ShareKeyStorageKey = "planner-share-key";
  private const byte SharePayloadVersion = 1;

  private static readonly SKColor ShareQrColor = new(0x51, 0x2B, 0xD4);

  public static MauiApp CreateMauiApp()
  {
    var builder = MauiApp.CreateBuilder();
    builder
      .UseMauiApp<App>()
      .UseMauiCommunityToolkit()
      .UseSkiaSharp()
      .UseCodeSoupCafeMaui()
      .UseBarcodeScanning()
      .ConfigureFonts(fonts =>
      {
        fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
        fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
      });

    AddPlanner(builder.Services);

#if DEBUG
    builder.Logging.AddDebug();
#endif

    return builder.Build();
  }

  private static void AddPlanner(IServiceCollection services)
  {
    SQLitePCL.Batteries_V2.Init();
    services.AddSingleton(TimeProvider.System);
    services.AddSingleton(_ => new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, PlannerDatabaseName)));
    services.AddSingleton<IPlannerRepository, SqlitePlannerRepository>();
    services.AddSingleton<IQrCodeImageFactory>(_ => new QrCodeImageFactory(new QrCodeBrand(ShareQrColor, null)));
    services.AddSingleton(_ => new SharePayloadCodec(new ShareSigner(SecureStorage.Default, ShareKeyStorageKey), SharePayloadVersion));
    services.AddSingleton<PlannerViewModel>();
    services.AddTransient<PlannerPage>();
  }
}
