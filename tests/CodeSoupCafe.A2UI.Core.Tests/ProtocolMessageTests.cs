using System.Text.Json;
using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class ProtocolMessageTests
{
  [Theory]
  [InlineData(SpecExamples.UpdateComponentsProfileCard, typeof(UpdateComponentsMessage))]
  [InlineData(SpecExamples.UpdateDataModelName, typeof(UpdateDataModelMessage))]
  [InlineData(SpecExamples.UpdateDataModelFirstName, typeof(UpdateDataModelMessage))]
  [InlineData(SpecExamples.UpdateDataModelRemove, typeof(UpdateDataModelMessage))]
  [InlineData(SpecExamples.UpdateDataModelReplace, typeof(UpdateDataModelMessage))]
  [InlineData(SpecExamples.DeleteSurface, typeof(DeleteSurfaceMessage))]
  [InlineData(SpecExamples.CallRendererFunction, typeof(CallRendererFunctionMessage))]
  [InlineData(SpecExamples.AgentFunctionResponseSuccess, typeof(AgentFunctionResponseMessage))]
  [InlineData(SpecExamples.AgentFunctionResponseFailure, typeof(AgentFunctionResponseMessage))]
  public void SpecExample_ParsesToItsMessage(string json, Type messageType)
  {
    AgentToRendererEnvelope.Parse(json).Message.Should().BeOfType(messageType);
  }

  [Fact]
  public void UpdateDataModel_TellsNullApartFromMissing()
  {
    var remove = (UpdateDataModelMessage)AgentToRendererEnvelope.Parse(SpecExamples.UpdateDataModelRemove).Message;
    var missing = (UpdateDataModelMessage)AgentToRendererEnvelope.Parse("""{"version": "1.0", "updateDataModel": {"surfaceId": "s"}}""").Message;

    remove.Value.ValueKind.Should().Be(JsonValueKind.Null);
    missing.Value.ValueKind.Should().Be(JsonValueKind.Undefined);
  }

  [Fact]
  public void CallRendererFunction_ReadsTheCallDirective()
  {
    var message = (CallRendererFunctionMessage)AgentToRendererEnvelope.Parse(SpecExamples.CallRendererFunction).Message;

    message.CallFunction.Call.Should().Be("getScreenResolution");
    message.CallFunction.CatalogId.Should().Be(A2UIConstants.BasicCatalogId);
    message.CallFunction.Args!["screenIndex"]!.GetValue<int>().Should().Be(0);
  }

  [Theory]
  [InlineData("""{"updateDataModel": {"surfaceId": "s", "value": 1}}""")]
  [InlineData("""{"version": "0.9", "deleteSurface": {"surfaceId": "s"}}""")]
  [InlineData("""{"version": "1.0"}""")]
  [InlineData("""{"version": "1.0", "deleteSurface": {"surfaceId": "a"}, "updateDataModel": {"surfaceId": "a", "value": 1}}""")]
  [InlineData("""{"version": "1.0", "deleteSurface": {}}""")]
  [InlineData("not json")]
  public void InvalidEnvelope_FailsWithValidationFailed(string json)
  {
    var parse = () => AgentToRendererEnvelope.Parse(json);

    parse.Should().Throw<A2UIProtocolException>().Which.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public void Action_SerializesLikeTheSpecExample()
  {
    var envelope = new RendererToAgentEnvelope
    {
      Action = new ActionMessage
      {
        Name = "submitForm",
        SurfaceId = "contact_form_1",
        SourceComponentId = "submit_button",
        Timestamp = "2026-06-02T08:57:23Z",
        UserMessage = "Submitted contact form",
        Context = new JsonObject { ["isSubscribed"] = true },
      },
    };

    ShouldMatch(envelope.ToJson(), SpecExamples.Action);
  }

  [Fact]
  public void CallAgentFunction_SerializesLikeTheSpecExample()
  {
    var envelope = new RendererToAgentEnvelope
    {
      CallAgentFunction = new CallAgentFunctionMessage
      {
        SurfaceId = "contact_form_1",
        FunctionCallId = "verify_provider_99",
        CallFunction = new FunctionCallPayload { Call = "verifyProvider", CatalogId = "https://example.com/catalogs/healthcare.json", Args = new JsonObject { ["providerId"] = "PRV-102" } },
      },
    };

    ShouldMatch(envelope.ToJson(), SpecExamples.CallAgentFunction);
  }

  [Fact]
  public void RendererFunctionResponses_SerializeLikeTheSpecExamples()
  {
    ShouldMatch(RendererToAgentEnvelope.ForFunctionValue("get_device_resolution_123", new JsonArray(1920, 1080)).ToJson(), SpecExamples.RendererFunctionResponseSuccess);
    ShouldMatch(
      RendererToAgentEnvelope.ForFunctionError("get_device_resolution_123", A2UIErrorCodes.ExecutionError, "Failed to query screen resolution.").ToJson(),
      SpecExamples.RendererFunctionResponseFailure);
  }

  [Fact]
  public void Error_SerializesLikeTheSpecExample()
  {
    var envelope = RendererToAgentEnvelope.ForError(A2UIErrorCodes.InvalidFunctionCall, "Malformed callRendererFunction payload.", functionCallId: "delete_file_call_9");

    ShouldMatch(envelope.ToJson(), SpecExamples.ErrorFunctionInvocation);
  }

  private static void ShouldMatch(string actual, string expected) =>
    JsonNode.DeepEquals(JsonNode.Parse(actual), JsonNode.Parse(expected)).Should().BeTrue($"{actual} should equal {expected}");
}
