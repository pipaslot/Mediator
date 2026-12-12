using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// A result DTO carries a <see cref="Permit"/> property. Unlike the get-only DTO properties in <see cref="SerializerOptionsMismatchTests"/>,
/// the permit must arrive intact also when both sides set <c>IgnoreReadOnlyProperties</c>, because a lost permit silently
/// turns into the default unavailable state and hides the button.
/// </summary>
public class PermitRoundTripTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Execute_DtoWithPermit_PermitArrivesIntact(bool ignoreReadOnlyProperties)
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
        Assert.Equal(GetDetailHandler.Permit, response.Result.CanEdit);
    }

    private record GetDetail : IRequest<Detail>;

    private record Detail
    {
        public Permit CanEdit { get; init; }
    }

    private class GetDetailHandler : IRequestHandler<GetDetail, Detail>
    {
        public static readonly Permit Permit = new(PermitStatus.Disabled, "The record is locked.");

        public Task<Detail> Handle(GetDetail action, CancellationToken cancellationToken) => Task.FromResult(new Detail { CanEdit = Permit });
    }
}
