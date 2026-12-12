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
    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Allow)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void ToPermit_SingleRule_MapsOutcome(RuleOutcome outcome, AccessType expected)
    {
        var permit = new Rule("Name", "Value", outcome).ToPermit();

        Assert.Equal(expected, permit.Access);
    }

    [Fact]
    public void ToPermit_DenyAndUnavailable_UnavailableWinsLikeInPipeline()
    {
        var permit = (Rule.Deny("Denied.") & Rule.Unavailable("Hidden.")).ToPermit();

        Assert.Equal(AccessType.Unavailable, permit.Access);
    }

    [Fact]
    public void ToPermit_WithoutFormatter_ReasonIsFormattedByDefaultFormatter()
    {
        var rules = new RuleSet(Rule.Deny("Denied."));

        var permit = rules.ToPermit();

        Assert.Equal(new DefaultNodeFormatter().Format(rules.Reduce()), permit.Reason);
    }

    [Fact]
    public void ToPermit_WithFormatter_ReasonIsFormattedByGivenFormatter()
    {
        var formatter = Substitute.For<INodeFormatter>();
        formatter.Format(Arg.Any<IRecursiveNode>()).Returns("Custom.");

        var permit = Rule.Deny("Denied.").ToPermit(formatter);

        Assert.Equal("Custom.", permit.Reason);
    }

    [Fact]
    public async Task ToPermit_Policy_UsesFormatterRegisteredInServices()
    {
        IPolicy policy = Rule.Deny("Denied.");

        var formatter = Substitute.For<INodeFormatter>();
        formatter.Format(Arg.Any<IRecursiveNode>()).Returns("Custom.");
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(INodeFormatter)).Returns(formatter);

        var permit = await policy.ToPermit(services);

        Assert.Equal(new Permit(AccessType.Deny, "Custom."), permit);
    }
}
