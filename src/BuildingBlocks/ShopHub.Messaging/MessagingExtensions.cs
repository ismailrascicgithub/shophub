using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.RabbitMQ;
using Wolverine.SqlServer;
using Wolverine.ErrorHandling;
using Microsoft.Extensions.DependencyInjection;

namespace ShopHub.Messaging;

public static class MessagingExtensions
{

    public static WebApplicationBuilder AddShopHubMessaging(
        this WebApplicationBuilder builder,
        MessagingParticipant participant,
        Assembly handlerAssembly)
    {
        var connectionString =
            builder.Configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Database connection string is missing.");

        var rabbitMq = builder.Configuration
            .GetRequiredSection(RabbitMqOptions.SectionName)
            .Get<RabbitMqOptions>()
            ?? throw new InvalidOperationException(
                "RabbitMQ configuration is missing.");

        builder.Services.AddHealthChecks()
            .AddCheck<RabbitMqHealthCheck>(
                "rabbitmq",
                tags: ["ready"]);

        builder.Host.UseWolverine(options =>
        {
            options.Discovery.IncludeAssembly(handlerAssembly);

            options.PersistMessagesWithSqlServer(
                connectionString,
                "wolverine");

            options.UseEntityFrameworkCoreTransactions();

            options.UseRabbitMq(rabbitMq.CreateConnectionUri())
                .AutoProvision();

            options.Policies.UseDurableLocalQueues();

            options.Policies.UseDurableInboxOnAllListeners();

            options.Policies.UseDurableOutboxOnAllSendingEndpoints();

            options.OnException<Exception>()
                .RetryWithCooldown(
                    TimeSpan.FromSeconds(1),
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromSeconds(15))
                .Then.MoveToErrorQueue();

            switch (participant)
            {
                case MessagingParticipant.Order:
                    ConfigureOrder(options);
                    break;

                case MessagingParticipant.Inventory:
                    ConfigureInventory(options);
                    break;

                case MessagingParticipant.Payment:
                    ConfigurePayment(options);
                    break;

                case MessagingParticipant.Basket:
                    ConfigureBasket(options);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(participant));
            }
        });

        return builder;
    }

    private static void ConfigureOrder(
        WolverineOptions options)
    {
        options.ListenToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<OrderCreated>()
            .ToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<ReserveStock>()
            .ToRabbitQueue(CheckoutQueues.Inventory);

        options.PublishMessage<CommitStock>()
            .ToRabbitQueue(CheckoutQueues.Inventory);

        options.PublishMessage<ReleaseStock>()
            .ToRabbitQueue(CheckoutQueues.Inventory);

        options.PublishMessage<ProcessPayment>()
            .ToRabbitQueue(CheckoutQueues.Payment);

        options.PublishMessage<OrderConfirmed>()
            .ToRabbitQueue(CheckoutQueues.Basket);

        options.PublishMessage<OrderCancelled>()
            .ToRabbitQueue(CheckoutQueues.Order);
    }

    private static void ConfigureInventory(
        WolverineOptions options)
    {
        options.ListenToRabbitQueue(CheckoutQueues.Inventory);

        options.PublishMessage<StockReserved>()
            .ToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<StockRejected>()
            .ToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<StockCommitted>()
            .ToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<StockReleased>()
            .ToRabbitQueue(CheckoutQueues.Order);
    }

    private static void ConfigurePayment(
        WolverineOptions options)
    {
        options.ListenToRabbitQueue(CheckoutQueues.Payment);

        options.PublishMessage<PaymentSucceeded>()
            .ToRabbitQueue(CheckoutQueues.Order);

        options.PublishMessage<PaymentFailed>()
            .ToRabbitQueue(CheckoutQueues.Order);
    }

    private static void ConfigureBasket(
        WolverineOptions options)
    {
        options.ListenToRabbitQueue(CheckoutQueues.Basket);
    }
}