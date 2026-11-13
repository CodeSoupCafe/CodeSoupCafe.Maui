
namespace CodeSoupCafe.Maui.Infrastructure
{
  using CodeSoupCafe.Maui.Infrastructure.Contracts;
  using Splat;
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class DependencyRegistrar
  {
    // TODO: Fix later
    public const string AssemblyName = "BurnCalc";

    private static readonly MemoizingMRUCache<string, Type> typeCache = new MemoizingMRUCache<string, Type>((type, _) => Type.GetType(type, false), 20);

    public static Lazy<List<Type>> AssemblyTypes => new Lazy<List<Type>>(() => AppDomain.CurrentDomain.GetAssemblies()
        .Where(x => x.FullName.StartsWith(AssemblyName))
        .SelectMany(x => x.GetTypes()).ToList());

    public static void RegisterAssemblyServices(this IMutableDependencyResolver resolver)
    {
      try
      {
        //new AutoMapperRegistrar().Register();

        var registrarNames = AssemblyTypes.Value.Where(x => typeof(IRegistrarModule).IsAssignableFrom(x) && !x.IsInterface && !x.IsAbstract).ToList(); // .Select(x => x.AssemblyQualifiedName)

        foreach (var registrar in registrarNames)
        //if (ReallyFindType(registrarName, false) is Type registrar)
        {
          var ctor = registrar.GetConstructors().First();
          var createdActivator = Activator.GetActivator<IRegistrarModule>(ctor);

          createdActivator().Register();
        }
      }
      catch (Exception ex)
      {
        LogHost.Default.Error(ex, ex.Message);
      }
    }
    /*
        public static Type ReallyFindType(string type, bool throwOnFailure)
        {
          lock (typeCache)
          {
            var ret = typeCache.Get(type);
            if (ret != null || !throwOnFailure) return ret;
            throw new TypeLoadException();
          }
        }
    */
  }
}
