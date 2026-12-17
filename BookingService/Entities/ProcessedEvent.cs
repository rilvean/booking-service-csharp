namespace BookingService.Entities;

public class ProcessedEvent
{
    public Guid EventId { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }

    private ProcessedEvent() { }

    public static ProcessedEvent Create(Guid eventId, DateTimeOffset processedAt)
        => new()
        {
            EventId = eventId,
            ProcessedAt = processedAt
        };
}