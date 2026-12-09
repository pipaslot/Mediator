using Demo.Contracts.Tickets;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;

namespace Demo.Server.Tests.TestInfrastructure;

/// <summary>
/// Client side of <see cref="DemoTestHost"/>: a mediator sending actions over HTTP, as one signed in user
/// </summary>
public sealed class DemoClient : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;

    internal DemoClient(ServiceProvider services)
    {
        _services = services;
        _scope = services.CreateAsyncScope();
    }

    public IServiceProvider Services => _scope.ServiceProvider;

    public IMediator Mediator => Services.GetRequiredService<IMediator>();

    /// <summary>
    /// Creates a ticket with a unique title, so that a test does not depend on the tickets of other tests
    /// </summary>
    /// <param name="titlePrefix">Start of the title, followed by a unique suffix</param>
    /// <param name="attachment">Optional attachment uploaded with the ticket</param>
    /// <returns>Id of the new ticket</returns>
    public async Task<int> CreateTicket(string titlePrefix = "Test", TicketAttachmentUploadDto? attachment = null)
    {
        var title = $"{titlePrefix} {Guid.NewGuid():N}";
        await Mediator.DispatchUnhandled(new TicketCreateCommand(new TicketCreateDto { Title = title, Description = "Created by a test" }, attachment));
        var tickets = await Mediator.ExecuteUnhandled(new TicketListQuery());
        return tickets.Single(t => t.Title == title).Id;
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
    }
}
