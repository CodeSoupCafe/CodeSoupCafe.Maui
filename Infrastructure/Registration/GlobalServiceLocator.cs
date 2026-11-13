namespace CodeSoupCafe.Maui.Infrastructure
{
  using Splat;
  using System;
  using System.Collections.Generic;

  public class GlobalServiceLocator : IDependencyResolver
  {
    public delegate T ObjectActivator<T>(params object[] args);

    public static void Register<TService>(Func<object> createTypeClosure)
    {
      Locator.CurrentMutable.Register(createTypeClosure, typeof(TService));
    }

    public static void Register<TService>(Func<object> createTypeClosure, string name)
    {
      Locator.CurrentMutable.Register(createTypeClosure, typeof(TService), name);
    }

    public static void RegisterSingleton<TService>(TService instance)
    {
      Locator.CurrentMutable.RegisterConstant(instance, typeof(TService));
    }

    public static void RegisterSingleton<TService>(TService instance, string name)
    {
      Locator.CurrentMutable.RegisterConstant(instance, typeof(TService), name);
    }

    public static void RegisterLazySingleton(Type type, Func<object> createTypeClosure)
    {
      Locator.CurrentMutable.RegisterLazySingleton(createTypeClosure, type);
    }

    public static void RegisterLazySingleton<TService>(Func<object> createTypeClosure)
    {
      Locator.CurrentMutable.RegisterLazySingleton(createTypeClosure, typeof(TService));
    }

    public static void RegisterLazySingleton(Type type, Func<object> createTypeClosure, string name)
    {
      Locator.CurrentMutable.RegisterLazySingleton(createTypeClosure, type, name);
    }

    public static void RegisterLazySingleton<TService>(Func<object> createTypeClosure, string name)
    {
      Locator.CurrentMutable.RegisterLazySingleton(createTypeClosure, typeof(TService), name);
    }

    public object GetService(Type serviceType, string contract = null)
    {
      return Locator.Current.GetService(serviceType, contract);
    }

    public IEnumerable<object> GetServices(Type serviceType, string contract = null)
    {
      return Locator.Current.GetServices(serviceType, contract);
    }

    public static TService GetService<TService>()
    {
      return Locator.Current.GetService<TService>();
    }

    public static TService GetService<TService>(Type type)
    {
      return (TService)Locator.Current.GetService(type);
    }

    public static IEnumerable<TService> GetServices<TService>()
    {
      return Locator.Current.GetServices<TService>();
    }

    public static dynamic GetNamedInstance(Type type, string key)
    {
      return Locator.Current.GetService(type, key);
    }

    public static dynamic GetNamedInstance<TService>(string key)
    {
      return Locator.Current.GetService(typeof(TService), key);
    }

    //public static void RegisterAssemblyServices()
    //{
    //  Locator.CurrentMutable.RegisterAssemblyServices();
    //}

    //public static void RegisterNamedTypes<T>()
    //{
    //  RegisterNamedTypes<T>(DependencyRegistrar.AssemblyTypes.Value.Where(x => typeof(T).IsAssignableFrom(x) && !x.IsInterface && !x.IsAbstract));
    //}

    //public static void RegisterNamedTypes<T>(IEnumerable<Type> objectRefs, bool isInstance = true)
    //{
    //  foreach (var objectRef in objectRefs)
    //  {
    //    object CreateObjectClosure()
    //    {
    //      var defaultConstructor = objectRef.GetConstructors().First();
    //      var parameterArray = defaultConstructor.GetParameters().Select(x => Locator.Current.GetService(x.ParameterType));

    //      return Activator.GetActivator<T>(defaultConstructor)(parameterArray);
    //    };

    //    if (isInstance)
    //      RegisterLazySingleton<T>(CreateObjectClosure, objectRef.Name);
    //    else
    //      Register<T>(CreateObjectClosure, objectRef.Name);
    //  }
    //}

    public bool HasRegistration(Type serviceType, string contract = null)
    {
      return Locator.CurrentMutable.HasRegistration(serviceType, contract);
    }

    #region IDisposable Support

    private bool disposedValue = false;

    protected virtual void Dispose(bool disposing)
    {
      if (!disposedValue)
      {
        if (disposing)
        {
        }

        disposedValue = true;
      }
    }

    public void Dispose()
    {
      Dispose(true);
    }

    public void Register(Func<object> factory, Type serviceType, string contract = null)
    {
      throw new NotImplementedException();
    }

    public void UnregisterCurrent(Type serviceType, string contract = null)
    {
      Locator.CurrentMutable.UnregisterCurrent(serviceType, contract);
    }

    public void UnregisterAll(Type serviceType, string contract = null)
    {
      Locator.CurrentMutable.UnregisterAll(serviceType, contract);
    }

    public IDisposable ServiceRegistrationCallback(Type serviceType, string contract, Action<IDisposable> callback)
    {
      return Locator.CurrentMutable.ServiceRegistrationCallback(serviceType, contract, callback);
    }

    #endregion IDisposable Support
  }
}