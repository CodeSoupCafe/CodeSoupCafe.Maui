using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Linq;
using System.Reflection;

namespace CodeSoupCafe.Maui.Infrastructure.Serialization
{
  public class InterfaceOnlyContractResolver : DefaultContractResolver
  {
    private readonly Type[] allowedTypes;

    public InterfaceOnlyContractResolver(Type[] allowedTypes)
    {
      this.allowedTypes = allowedTypes;
    }

    protected override JsonProperty CreateProperty(MemberInfo memberInfo, MemberSerialization memberSerialization)
    {
      JsonProperty property = base.CreateProperty(memberInfo, memberSerialization);

      property.ShouldSerialize = (instance) =>
      {
        var allowedType = allowedTypes.FirstOrDefault(type => type.IsAssignableFrom(memberInfo.DeclaringType));
        return allowedType != null && allowedType.GetProperties().Any(x => x.Name == property.UnderlyingName);
      };

      return property;
    }
  }
}