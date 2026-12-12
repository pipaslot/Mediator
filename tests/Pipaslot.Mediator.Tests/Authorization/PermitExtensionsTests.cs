using System;
using System.Threading.Tasks;
using NSubstitute;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// Evaluation of rules into a <see cref="Permit"/>: the status follows the same reduction as the pipeline and the reason comes
/// from the formatter. The permit value itself is covered by <see cref="PermitTests"/>.
/// </summary>
public class PermitExtensionsTests
{
    private readonly DefaultNodeFormatter _formatter = new();

    [Theory]
    [InlineData(RuleOutcome.Allow, PermitStatus.Enabled)]
    [InlineData(RuleOutcome.Deny, PermitStatus.Disabled)]
    [InlineData(RuleOutcome.Unavailable, PermitStatus.Unavailable)]
    [InlineData(RuleOutcome.Ignored, PermitStatus.Disabled)]
    public void ToPermit_SingleRule_MapsOutcome(RuleOutcome outcome, PermitStatus expected)
    {
        var permit = _formatter.ToPermit(new Rule("Name", "Value", outcome));

        Assert.Equal(expected, permit.Status);
    }

    [Fact]
    public void ToPermit_DenyAndUnavailable_UnavailableWinsLikeInPipeline()
    {
        var permit = _formatter.ToPermit(Rule.Deny("Denied.") & Rule.Unavailable("Hidden."));

        Assert.Equal(PermitStatus.Unavailable, permit.Status);
    }

    [Fact]
    public void ToPermit_DeniedRule_ReasonIsFormattedByFormatter()
    {
        var rules = new RuleSet(Rule.Deny("Denied."));

        var permit = _formatter.ToPermit(rules);

        Assert.Equal(_formatter.Format(rules.Reduce()), permit.Reason);
    }

    [Fact]
    public async Task ToPermit_Policy_IsResolvedBeforeEvaluation()
    {
        IPolicy policy = Rule.Deny("Denied.");

        var permit = await _formatter.ToPermit(policy, Substitute.For<IServiceProvider>());

        Assert.Equal(PermitStatus.Disabled, permit.Status);
    }
}
