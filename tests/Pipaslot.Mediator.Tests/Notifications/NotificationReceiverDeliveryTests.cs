using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Middlewares;
using Pipaslot.Mediator.Notifications;
using System;
using System.Linq;

namespace Pipaslot.Mediator.Tests.Notifications;

/// <summary>
/// A notification added through <see cref="INotificationProvider"/> outside of any mediator call, for both providers
/// <c>AddMediator</c> can register (with and without the context accessor). It goes straight to the notification
/// receiver, and without one it is lost with a warning. Notifications added inside a call are covered by
/// <c>NotificationPropagationTests</c>.
/// </summary>
public class NotificationReceiverDeliveryTests
{
    private const string Content = "secret content";
    private const string Source = "background job";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Add_OutsideMediatorCallWithoutReceiver_LogsWarningWithoutContent(bool addContextAccessor)
    {
        var (services, logger) = CreateServices(addContextAccessor, useReceiver: false);

        services.GetRequiredService<INotificationProvider>().AddWarning(Content, Source);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(Source, entry.Message);
        Assert.DoesNotContain(Content, entry.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Add_OutsideMediatorCallWithReceiver_RaisesReceiverAndLogsNothing(bool addContextAccessor)
    {
        var (services, logger) = CreateServices(addContextAccessor, useReceiver: true);
        Notification[]? received = null;
        services.GetRequiredService<INotificationReceiver>().NotificationReceived += (_, args) => received = args.Notifications.ToArray();

        services.GetRequiredService<INotificationProvider>().AddWarning(Content, Source);

        Assert.Equal(Content, Assert.Single(received!).Content);
        Assert.Empty(logger.Entries);
    }

    private static (IServiceProvider Services, TestLogger<INotificationProvider> Logger) CreateServices(bool addContextAccessor, bool useReceiver)
    {
        var logger = new TestLogger<INotificationProvider>();
        var collection = new ServiceCollection();
        collection.AddSingleton<ILogger<INotificationProvider>>(logger);
        var configurator = collection.AddMediator<HandlerExecutionMiddleware>(addContextAccessor);
        if (useReceiver)
        {
            configurator.UseNotificationReceiver();
        }

        return (collection.BuildServiceProvider().CreateScope().ServiceProvider, logger);
    }
}
