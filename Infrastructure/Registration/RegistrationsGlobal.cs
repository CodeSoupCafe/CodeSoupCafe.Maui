namespace CodeSoupCafe.Maui.Infrastructure
{
  using CodeSoupCafe.Maui.Infrastructure.Contracts;
  using Messaging;
  using Splat;

  public class Registrations : IRegistrarModule
  {
    public void Register()
    {
      // Logger
      var logger = new Logger
      {
        Level =
#if DEBUG
          Splat.LogLevel.Info
#else
          Splat.LogLevel.Fatal
#endif
      };

      GlobalServiceLocator.RegisterSingleton<ILogger>(logger);
      //GlobalServiceLocator.RegisterSingleton<IDataLoader>(new QueuedTaskPrioritizer());
      //GlobalServiceLocator.RegisterSingleton(new AppSubscriber());
      //builder.RegisterType<OcrReader>().AsImplementedInterfaces().InstancePerDependency();
    }
  }
}