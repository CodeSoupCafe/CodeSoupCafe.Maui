namespace CodeSoupCafe.Maui.Infrastructure.Serialization
{
  using System;
  using System.ComponentModel;
  using System.Globalization;

  public class TupleConverter<T1, T2, T3, T4, T5> : TypeConverter
  {
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
      return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
      var elements = Convert.ToString(value).Trim('(', ')').Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

      return (
        (T1)Enum.Parse(typeof(T1), elements[0].Replace("|", ", ")),
        (T2)Enum.Parse(typeof(T2), elements[1].Replace("|", ", ")),
        (T3)Enum.Parse(typeof(T3), elements[2].Replace("|", ", ")),
        (T4)Enum.Parse(typeof(T4), elements[3].Replace("|", ", ")),
        (T5)Enum.Parse(typeof(T5), elements[4].Replace("|", ", ")));
    }
  }

  public class TupleConverter<T1, T2> : TypeConverter
  {
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
      return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
      var elements = Convert.ToString(value).Trim('(', ')').Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

      return (
        (T1)Enum.Parse(typeof(T1), elements[0].Replace("|", ", ")),
        (T2)Enum.Parse(typeof(T2), elements[1].Replace("|", ", ")));
    }
  }

  public class TupleConverter<T1, T2, T3> : TypeConverter
  {
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
      return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
      var elements = Convert.ToString(value).Trim('(', ')').Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

      return (
        (T1)Enum.Parse(typeof(T1), elements[0].Replace("|", ", ")),
        (T2)Enum.Parse(typeof(T2), elements[1].Replace("|", ", ")),
        (T3)Enum.Parse(typeof(T3), elements[2].Replace("|", ", ")));
    }
  }
}