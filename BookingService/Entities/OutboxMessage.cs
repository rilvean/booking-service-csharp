using System.Text.Json;

namespace BookingService.Entities;

public class OutboxMessage
{
    public long Id { get; private set; }
    public string MessageType { get; private set; }
    public string Payload { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create<T>(T message, DateTimeOffset? createdAt)
    {
        var dt = createdAt ?? DateTimeOffset.UtcNow;
        
        return new OutboxMessage
        {
            Payload = JsonSerializer.Serialize(message),
            CreatedAt = dt,
            MessageType = typeof(T).FullName!,
        };
    }

    public void Process(DateTimeOffset processedAt)
    {
        ProcessedAt = processedAt;
    }
}