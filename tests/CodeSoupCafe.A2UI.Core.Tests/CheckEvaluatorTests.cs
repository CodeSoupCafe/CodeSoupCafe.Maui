using System.Text.Json.Nodes;
using CodeSoupCafe.A2UI.Core.Binding;
using CodeSoupCafe.A2UI.Core.Protocol;

namespace CodeSoupCafe.A2UI.Core.Tests;

public class CheckEvaluatorTests
{
  [Fact]
  public async Task BooleanCondition_FalseTakesTheRuleMessageWithErrorSeverity()
  {
    var outcome = await EvaluateAsync("""[{"condition": {"@call": "not", "args": {"value": true}}, "message": "Nope."}]""");

    outcome.IsValid.Should().BeFalse();
    outcome.FirstFailure.Should().Be(new CheckResult(false, "Nope.", CheckSeverity.Error, null));
  }

  [Fact]
  public async Task ValidationResultCondition_KeepsItsOwnMessageSeverityAndCode()
  {
    var outcome = await EvaluateAsync(
      """[{"condition": {"@path": "/card"}, "message": "Fallback."}]""",
      """{"card": {"valid": false, "code": "EXPIRED_CARD", "message": "The card has expired.", "severity": "warning"}}""");

    outcome.FirstFailure.Should().Be(new CheckResult(false, "The card has expired.", CheckSeverity.Warning, "EXPIRED_CARD"));
  }

  [Fact]
  public async Task ValidationResultWithoutMessage_FallsBackToTheRuleMessage()
  {
    var outcome = await EvaluateAsync("""[{"condition": {"@call": "email", "args": {"value": {"@path": "/email"}}}, "message": "Please enter a valid email address."}]""", """{"email": "bad"}""");

    outcome.FirstFailure!.Message.Should().Be("Please enter a valid email address.");
  }

  [Fact]
  public async Task PassingChecks_AreValidAndHaveNoFailure()
  {
    var outcome = await EvaluateAsync(
      """[{"condition": {"@call": "required", "args": {"value": {"@path": "/name"}}}}, {"condition": {"@path": "/agreed"}}]""",
      """{"name": "Ada", "agreed": true}""");

    outcome.IsValid.Should().BeTrue();
    outcome.FirstFailure.Should().BeNull();
    outcome.Results.Should().HaveCount(2);
  }

  [Fact]
  public async Task RuleWithoutACondition_IsAValidationError()
  {
    var evaluate = () => EvaluateAsync("""[{"message": "No condition."}]""");

    (await evaluate.Should().ThrowAsync<A2UIProtocolException>()).Which.Code.Should().Be(A2UIErrorCodes.ValidationFailed);
  }

  [Fact]
  public async Task NoChecks_IsValid()
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync("{}", "[]");

    CheckEvaluator.Evaluate(processor.Resolver, null, new ResolutionContext(surface, BindingScope.Root)).Should().BeSameAs(CheckOutcome.None);
  }

  private static async Task<CheckOutcome> EvaluateAsync(string checks, string dataModel = "{}")
  {
    var (processor, surface) = await BindingTests.CreateSurfaceAsync(dataModel, "[]");
    return CheckEvaluator.Evaluate(processor.Resolver, JsonNode.Parse(checks), new ResolutionContext(surface, BindingScope.Root));
  }
}
