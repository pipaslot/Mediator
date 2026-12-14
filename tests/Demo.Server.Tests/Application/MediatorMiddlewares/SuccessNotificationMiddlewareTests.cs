using Demo.Contracts.Tickets;
using Demo.Server.Application.MediatorMiddlewares;
using Demo.Server.Tests.TestInfrastructure;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Tests.Application.MediatorMiddlewares;

/// <summary>
/// A successful call over HTTP returns the notifications for the user beside its result. A command gets exactly one success
/// notification: its own, or the generic one of <see cref="SuccessNotificationMiddleware"/>. A second one would mean that the
/// middleware runs twice, or also for a nested call. A query gets none.
/// </summary>
public class SuccessNotificationMiddlewareTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Fact]
    public async Task Dispatch_CommandWithoutOwnNotification_ReturnsGenericSuccessNotification()
    {
        await using var client = host.CreateClient(Users.Customer);
        var ticketId = await client.CreateTicket();

        var response = await client.Mediator.Dispatch(new TicketCommentAddCommand(ticketId, new TicketCommentAddDto { Text = "Any news?" }));

        var notification = Assert.Single(response.Results.OfType<Notification>());
        Assert.Equal(SuccessNotificationMiddleware.DefaultMessage, notification.Content);
    }

    [Fact]
    public async Task Dispatch_CommandWithOwnNotification_ReturnsOnlyItsOwn()
    {
        await using var client = host.CreateClient(Users.Customer);

        var response = await client.Mediator.Dispatch(new TicketCreateCommand(new TicketCreateDto { Title = $"Test {Guid.NewGuid():N}" }));

        var notification = Assert.Single(response.Results.OfType<Notification>());
        Assert.EndsWith(" was created.", notification.Content);
    }

    [Fact]
    public async Task Execute_Query_ReturnsNoNotification()
    {
        await using var client = host.CreateClient(Users.Customer);

        var response = await client.Mediator.Execute(new TicketListQuery());

        Assert.Empty(response.Results.OfType<Notification>());
    }
}
