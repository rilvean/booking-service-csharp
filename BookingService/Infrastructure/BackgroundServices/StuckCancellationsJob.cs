using BookingService.Configuration;
using BookingService.Infrastructure.Data;

namespace BookingService.Infrastructure.BackgroundServices;

public class StuckCancellationsJob(
    IServiceScopeFactory scopeFactory,
    ILogger<StuckCancellationsJob> logger,
    ICurrentDateTimeProvider dateTimeProvider) : BackgroundService()
{
    const int MaxRetryCount = 3;
    
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await ProcessStuckBookings();
            }
            catch (Exception e)
            {
                logger.LogError(e, "Произошла ошибка при обработке зависших отмен. " +
                    "Следующая попытка будет выполнена позже.");
            }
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
            if (booking.CancellationRetryCount >= MaxRetryCount)
            {
                logger.LogWarning("Превышенно максимальное число попыток отмены брони id={Id}. " +
                    "Данная запись будет пропущена.", booking.Id);
                continue;
            }
            
            try
            {
                await bookingService.RetryCancelBooking(booking);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Произошла ошибка во время обработки зависшей брони id={Id}", booking.Id);
            }
        }
    }
}