using System.Text.Json;
using Azure.Messaging.ServiceBus;
using MemeTokenHub.PaymentService.Api.Domain;
using MemeTokenHub.PaymentService.Api.Repositories;

namespace MemeTokenHub.PaymentService.Api.Messaging;

public sealed class OutboxPublisher(
    IServiceScopeFactory scopeFactory,
    ServiceBusSender sender,
    TimeProvider timeProvider,
    IHostEnvironment environment,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly Action<ILogger, Exception?> LogPublishFailure = LoggerMessage.Define(
        LogLevel.Error,
        new EventId(1, nameof(LogPublishFailure)),
        "Failed to publish Payment Service outbox batch");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }

        using PeriodicTimer timer = new(PollInterval, timeProvider);
        do
        {
            await PublishBatchAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishBatchAsync(CancellationToken cancellationToken)
    {
        try
        {
            using IServiceScope scope = scopeFactory.CreateScope();
            IOutboxRepository repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            IReadOnlyCollection<OutboxMessage> messages = await repository.GetPendingAsync(50, cancellationToken);
            foreach (OutboxMessage message in messages)
            {
                IntegrationEventEnvelope envelope = new(
                    message.EventId,
                    message.EventType,
                    message.SchemaVersion,
                    message.OccurredAt,
                    message.CorrelationId,
                    "payment-service",
                    message.SubjectId,
                    JsonSerializer.Deserialize<JsonElement>(message.Payload));
                ServiceBusMessage serviceBusMessage = new(BinaryData.FromObjectAsJson(envelope))
                {
                    MessageId = message.EventId.ToString(),
                    Subject = message.EventType,
                    CorrelationId = message.CorrelationId,
                    ContentType = "application/json"
                };
                await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
                await repository.MarkPublishedAsync(message.EventId, timeProvider.GetUtcNow(), cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogPublishFailure(logger, exception);
        }
    }
}
