namespace CodeSoupCafe.Maui.Infrastructure
{
  using Splat;
  using System;
  using System.ComponentModel;
  using System.Diagnostics;

  public class Logger : ILogger
  {
    public LogLevel Level { get; set; }

    public void Write([Localizable(false)] string message, LogLevel logLevel)
    {
      if ((int)logLevel < (int)Level)
        return;

      Debug.WriteLine($"[{logLevel}] {message}");
    }

    public void Write([Localizable(false)] string message, [Localizable(false)] Type type, LogLevel logLevel) =>
      Write($"{type?.FullName}: {message}", logLevel);

    public void Write(Exception exception, [Localizable(false)] string message, LogLevel logLevel) =>
      Write($"{message}{Environment.NewLine}{exception}", logLevel);

    public void Write(Exception exception, [Localizable(false)] string message, [Localizable(false)] Type type, LogLevel logLevel) =>
      Write($"{type?.FullName}: {message}{Environment.NewLine}{exception}", logLevel);
  }
}
