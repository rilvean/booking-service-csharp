namespace BookingService.Configuration;

public class OutboxSettings
{
    public int BatchSize { get; set; } = 50;
    public TimeSpan Interval { get; set; } =  TimeSpan.FromSeconds(15);
}