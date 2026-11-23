namespace CodeSoupCafe.A2UI.Core.Protocol;

/// <summary>Protocol constants from the A2UI v1.0 specification.</summary>
public static class A2UIConstants
{
  public const string ProtocolVersion = "1.0";
  public const string BasicCatalogId = "https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json";
  public const string CommonTypesSchemaId = "https://a2ui.org/specification/v1_0/common_types.json";
  public const string RootComponentId = "root";
  public const string PathDirective = "@path";
  public const string CallDirective = "@call";
  public const string IndexFunction = "@index";
  public const string ChecksProperty = "@checks";
  public const string AccessibilityProperty = "@accessibility";
  public const string DirectivePrefix = "@";
  public const string EscapedDirectivePrefix = "@@";
}

/// <summary>Error codes the renderer sends. The names come from the v1.0 specification.</summary>
public static class A2UIErrorCodes
{
  public const string ValidationFailed = "VALIDATION_FAILED";
  public const string IntegrityError = "INTEGRITY_ERROR";
  public const string InvalidFunctionCall = "INVALID_FUNCTION_CALL";
  public const string ExpressionError = "EXPRESSION_ERROR";
  public const string ExecutionError = "EXECUTION_ERROR";
}

/// <summary>A protocol fault with the code the renderer reports to the agent.</summary>
public sealed class A2UIProtocolException(string code, string message, Exception? innerException = null) : Exception(message, innerException)
{
  public string Code { get; } = code;
}
