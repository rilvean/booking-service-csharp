using BookingService.Configuration;
using BookingService.Infrastructure.Data;

namespace BookingService.Infrastructure.BackgroundServices;

public class StuckCancellationsJob(
    IServiceScopeFactory scopeFactory,
    Logger<StuckCancellationsJob> logger,
    ICurrentDateTimeProvider dateTimeProvider) : BackgroundService()
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            await ProcessStuckBookings();
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ProcessStuckBookings()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<BookingRepository>();
        var bookingService = scope.ServiceProvider.GetRequiredService<Services.BookingService>();

        var cancellationRequestedBefore = dateTimeProvider.UtcNow() - Timeout;
        var stackedBookings = await repository.FindStuckCancellationsAsync(cancellationRequestedBefore);

        foreach (var booking in stackedBookings)
        {
            try
            {
                if (booking.CatalogRequestId.HasValue)
                {
                    await bookingService.RetryCancelBooking(booking.CatalogRequestId.Value);
                }
            }
            catch (Exception e)
            {
                logger.LogError(e, "Произошла ошибка во время обработки зависшей отмены");
            }
        }
    }
}