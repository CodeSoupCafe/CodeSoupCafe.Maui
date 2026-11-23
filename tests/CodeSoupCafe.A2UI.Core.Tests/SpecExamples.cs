namespace CodeSoupCafe.A2UI.Core.Tests;

/// <summary>JSON examples copied from the A2UI v1.0 specification (a2ui.org/specification/v1.0-a2ui).</summary>
internal static class SpecExamples
{
  public const string UpdateComponentsProfileCard = """
    {"version": "1.0", "updateComponents": {"surfaceId": "user_profile_card", "components": [
      {"id": "root", "component": "Column", "children": ["user_name", "user_title"]},
      {"id": "user_name", "component": "Text", "text": "John Doe"},
      {"id": "user_title", "component": "Text", "text": "Software Engineer"}]}}
    """;

  public const string UpdateDataModelName = """{"version": "1.0", "updateDataModel": {"surfaceId": "user_profile_card", "path": "/user/name", "value": "Jane Doe"}}""";

  public const string UpdateDataModelFirstName = """{"version": "1.0", "updateDataModel": {"surfaceId": "surface_123", "path": "/user/firstName", "value": "Alice"}}""";

  public const string UpdateDataModelRemove = """{"version": "1.0", "updateDataModel": {"surfaceId": "surface_123", "path": "/user/tempData", "value": null}}""";

  public const string UpdateDataModelReplace = """
    {"version": "1.0", "updateDataModel": {"surfaceId": "surface_123", "value": {
      "user": {"firstName": "Alice", "lastName": "Smith"}, "preferences": {"theme": "dark"}}}}
    """;

  public const string DeleteSurface = """{"version": "1.0", "deleteSurface": {"surfaceId": "user_profile_card"}}""";

  public const string CallRendererFunction = """
    {"version": "1.0", "callRendererFunction": {"functionCallId": "get_device_resolution_123", "callFunction": {
      "@call": "getScreenResolution", "catalogId": "https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json", "args": {"screenIndex": 0}}}}
    """;

  public const string AgentFunctionResponseSuccess = """{"version": "1.0", "agentFunctionResponse": {"functionCallId": "verify_provider_99", "value": {"valid": true, "name": "Acme Provider"}}}""";

  public const string AgentFunctionResponseFailure = """
    {"version": "1.0", "agentFunctionResponse": {"functionCallId": "verify_provider_99", "error": {"code": "PROVIDER_NOT_FOUND", "message": "Provider ID PRV-102 was not found."}}}
    """;

  public const string Action = """
    {"version": "1.0", "action": {"name": "submitForm", "surfaceId": "contact_form_1", "sourceComponentId": "submit_button",
      "timestamp": "2026-06-02T08:57:23Z", "userMessage": "Submitted contact form", "context": {"isSubscribed": true}}}
    """;

  public const string CallAgentFunction = """
    {"version": "1.0", "callAgentFunction": {"surfaceId": "contact_form_1", "functionCallId": "verify_provider_99", "callFunction": {
      "@call": "verifyProvider", "catalogId": "https://example.com/catalogs/healthcare.json", "args": {"providerId": "PRV-102"}}}}
    """;

  public const string RendererFunctionResponseSuccess = """{"version": "1.0", "rendererFunctionResponse": {"functionCallId": "get_device_resolution_123", "value": [1920, 1080]}}""";

  public const string RendererFunctionResponseFailure = """
    {"version": "1.0", "rendererFunctionResponse": {"functionCallId": "get_device_resolution_123", "error": {"code": "EXECUTION_ERROR", "message": "Failed to query screen resolution."}}}
    """;

  public const string ErrorFunctionInvocation = """
    {"version": "1.0", "error": {"code": "INVALID_FUNCTION_CALL", "message": "Malformed callRendererFunction payload.", "functionCallId": "delete_file_call_9"}}
    """;

  // Scope resolution example: data model plus component definitions.
  public const string ScopeDataModel = """
    {"company": "Acme Corp", "employees": [{"name": "Alice", "role": "Engineer"}, {"name": "Bob", "role": "Designer"}]}
    """;

  public const string ScopeComponents = """
    [{"id": "employee_list", "component": "List", "children": {"path": "/employees", "componentId": "employee_card_template"}},
     {"id": "employee_card_template", "component": "Column", "children": ["name_text", "company_text"]},
     {"id": "name_text", "component": "Text", "text": {"@path": "name"}},
     {"id": "company_text", "component": "Text", "text": {"@path": "/company"}}]
    """;

  public const string FormatStringWelcome = """
    {"id": "user_welcome", "component": "Text", "text": {"@call": "formatString", "args": {"value": "Hello, ${/user/firstName}! Welcome back to ${/appName}."}}}
    """;

  public const string AgentEventButton = """
    {"id": "submit_button", "component": "Button", "child": "submit_button_label", "action": {"event": {"name": "submit_form", "userMessage": "Submitted order #123", "context": {"itemId": "123"}}}}
    """;
}
