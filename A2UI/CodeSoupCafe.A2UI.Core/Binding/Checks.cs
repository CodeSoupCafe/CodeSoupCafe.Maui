namespace CodeSoupCafe.A2UI.Core.Binding;

using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Functions;
using CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>Severity of a failed check. The spec default is error.</summary>
public enum CheckSeverity
{
  Error = 0,
  Warning = 1,
  Info = 2,
}

/// <summary>One CheckRule after coercion to a ValidationResult.</summary>
public sealed record CheckResult(bool IsValid, string? Message, CheckSeverity Severity, string? Code);

/// <summary>The results of a component's @checks, in rule order.</summary>
public sealed record CheckOutcome(IReadOnlyList<CheckResult> Results)
{
  /// <summary>No checks, so nothing fails.</summary>
  public static CheckOutcome None { get; } = new([]);

  /// <summary>The checks could not run. It counts as a failure, so a button stays disabled.</summary>
  public static CheckOutcome Unavailable { get; } = new([new CheckResult(false, null, CheckSeverity.Error, null)]);

  public bool IsValid => Results.All(result => result.IsValid);

  /// <summary>The first failed check.</summary>
  public CheckResult? FirstFailure => Results.FirstOrDefault(result => !result.IsValid);

  /// <summary>The failure to show: the first one that has a message, else the first one.</summary>
  public CheckResult? ShownFailure => Results.FirstOrDefault(result => !result.IsValid && !string.IsNullOrEmpty(result.Message)) ?? FirstFailure;
}

/// <summary>Evaluates CheckRule lists with the v1.0 coercion: true is valid, false takes the rule message, a ValidationResult falls back to it.</summary>
public static class CheckEvaluator
{
  private const string ConditionProperty = "condition";
  private const string CodeProperty = "code";

  private static readonly IReadOnlyDictionary<string, CheckSeverity> Severities = new Dictionary<string, CheckSeverity>(StringComparer.Ordinal)
  {
    [ValidationResults.ErrorSeverity] = CheckSeverity.Error,
    ["warning"] = CheckSeverity.Warning,
    ["info"] = CheckSeverity.Info,
  };

  public static CheckOutcome Evaluate(DynamicValueResolver resolver, JsonNode? checks, ResolutionContext context)
  {
    ArgumentNullException.ThrowIfNull(resolver);
    return checks switch
    {
      null => CheckOutcome.None,
      JsonArray rules => new CheckOutcome(rules.Select(rule => EvaluateRule(resolver, rule, context)).ToArray()),
      _ => throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, $"'{A2UIConstants.ChecksProperty}' must be an array of check rules."),
    };
  }

  private static CheckResult EvaluateRule(DynamicValueResolver resolver, JsonNode? rule, ResolutionContext context)
  {
    if (rule is not JsonObject { } checkRule || checkRule[ConditionProperty] is not JsonObject condition)
    {
      throw new A2UIProtocolException(A2UIErrorCodes.ValidationFailed, "A check rule needs a condition that is a binding or a function call.");
    }

    var fallbackMessage = DynamicValueResolver.ToText(checkRule[ValidationResults.MessageProperty]);
    var resolved = resolver.Resolve(condition, context);
    if (resolved is JsonObject result && result[ValidationResults.ValidProperty] is JsonValue valid && valid.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
    {
      var isValid = valid.GetValue<bool>();
      return new CheckResult(
        isValid,
        isValid ? null : DynamicValueResolver.ToText(result[ValidationResults.MessageProperty]) ?? fallbackMessage,
        Severities.GetValueOrDefault(DynamicValueResolver.ToText(result[ValidationResults.SeverityProperty]) ?? string.Empty, CheckSeverity.Error),
        DynamicValueResolver.ToText(result[CodeProperty]));
    }

    var passed = DynamicValueResolver.ToBoolean(resolved);
    return new CheckResult(passed, passed ? null : fallbackMessage, CheckSeverity.Error, null);
  }
}
