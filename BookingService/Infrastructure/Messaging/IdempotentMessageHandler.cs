using BookingService.Configuration;
using BookingService.Entities;
using BookingService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookingService.Infrastructure.Messaging;

public class IdempotentMessageHandler(
    BookingRepository repository,
    ILogger<IdempotentMessageHandler> logger,
    ICurrentDateTimeProvider dateTimeProvider)
{
    public async Task Handle((Guid eventId, Guid requestId, string eventName) message,
        Func<Task> handler)
    {
        if (await repository.IsProcessedEvent(message.eventId))
        {
            logger.LogWarning("Событие уже обработано: eventId={EventId}", message.eventId);
            return;
        }

        logger.LogInformation(
            "Получено событие {EventName}: eventId={EventId}, requestId={RequestId}",
            message.eventName,
            message.eventId,
            message.requestId);

        repository.AddProcessedEvent(ProcessedEvent.Create(message.eventId, dateTimeProvider.UtcNow()));

        try
        {
            await handler();

            if (repository.HasChanges())
                await repository.SaveAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "PK_processed_events"
            })
        {
            logger.LogWarning("Событие уже обработано параллельно: eventId={EventId}", message.eventId);
            repository.ClearContext();
        }
        catch
        {
            repository.ClearContext();
            throw;
        }
    }
}