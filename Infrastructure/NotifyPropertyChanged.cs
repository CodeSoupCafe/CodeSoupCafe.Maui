namespace CodeSoupCafe.Maui.Infrastructure;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

public abstract class NotifyPropertyChanged : INotifyPropertyChanged
{
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    private event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T backingStore, T value,
        [CallerMemberName] string propertyName = "",
        Action? onChanged = null)
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;

        onChanged?.Invoke();
        OnPropertyChanged(propertyName);

        return true;
    }

    // A signal is not data; serializing it makes the cached JSON unreadable.
    [JsonIgnore]
    public IObservable<string> WhenPropertyChanged
    {
        get => Signal
            .FromEventPattern<PropertyChangedEventHandler, PropertyChangedEventArgs>(
                h => PropertyChanged += h,
                h => PropertyChanged -= h)
            .Select(x => x.EventArgs.PropertyName ?? "");
    }

    protected void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
