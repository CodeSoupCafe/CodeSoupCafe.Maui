namespace CodeSoupCafe.Maui.Infrastructure.Views.Behaviors
{
  using global::Microsoft.Maui;
using global::Microsoft.Maui.Controls;
using global::Microsoft.Maui.Graphics;
  using System;

  public class EntryBehaviorAdapter : Behavior<Entry>
  {
    protected Action<Entry, string>? ValidationCheck;

    public static readonly BindableProperty StringValueProperty = BindableProperty.Create(nameof(StringValue), typeof(string),
                                        typeof(EntryBehaviorAdapter), string.Empty);

    public static readonly BindableProperty ErrorMessageProperty = BindableProperty.Create(nameof(ErrorMessage), typeof(string),
                                        typeof(EntryBehaviorAdapter), string.Empty);

    public static readonly BindableProperty HasErrorProperty = BindableProperty.Create(nameof(HasError), typeof(bool),
                                        typeof(EntryBehaviorAdapter), false);

    public string StringValue
    {
      get => (string)GetValue(StringValueProperty);
      set => SetValue(StringValueProperty, value);
    }

    public string ErrorMessage
    {
      get => (string)GetValue(ErrorMessageProperty);
      set
      {
        HasError = StringValue?.Length > 0 &&
          !string.IsNullOrWhiteSpace(value);

        SetValue(ErrorMessageProperty, value);
      }
    }

    public bool HasError
    {
      get => (bool)GetValue(HasErrorProperty);
      set => SetValue(HasErrorProperty, value);
    }

    protected override void OnAttachedTo(Entry bindable)
    {
      base.OnAttachedTo(bindable);

      bindable.TextChanged += TextChanged_Handler;
    }

    protected override void OnDetachingFrom(Entry bindable)
    {
      base.OnDetachingFrom(bindable);
    }

    protected virtual void TextChanged_Handler(object sender, TextChangedEventArgs e)
    {
      ValidationCheck?.Invoke(((Entry)sender), e.NewTextValue);
    }
  }
}