using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A result DTO carries a <see cref="RuleSet"/> property that the client evaluates itself. Unlike the get-only DTO properties in
/// <see cref="SerializerOptionsMismatchTests"/>, the rules must arrive intact also when both sides set <c>IgnoreReadOnlyProperties</c>,
/// because lost rules silently change what the user is allowed to do in the UI.
/// </summary>
public class RuleSetInResultRoundTripTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Execute_DtoWithRuleSet_RulesArriveIntact(bool ignoreReadOnlyProperties)
    {
        await using var host = await MediatorTestHost.Start(
            server: s => s
                .AddActions([typeof(GetDetail)])
                .AddHandlers([typeof(GetDetailHandler)]),
            client: c => c.AddActions([typeof(GetDetail)]),
            serverOptions: o => o.IgnoreReadOnlyProperties = ignoreReadOnlyProperties,
            clientOptions: o => o.IgnoreReadOnlyProperties = ignoreReadOnlyProperties);

        var response = await host.Client.Execute(new GetDetail());

        Assert.True(response.Success, response.GetErrorMessage());
        var rule = Assert.Single(response.Result.CanEdit!.Rules);
        Assert.Equal((RuleOutcome.Deny, "The record is locked."), (rule.Outcome, rule.Value));
    }

    private record GetDetail : IRequest<Detail>;

    private record Detail
    {
        public RuleSet? CanEdit { get; init; }
    }

    private class GetDetailHandler : IRequestHandler<GetDetail, Detail>
    {
        public Task<Detail> Handle(GetDetail action, CancellationToken cancellationToken)
            => Task.FromResult(new Detail { CanEdit = Rule.Deny("The record is locked.") });
    }
}
