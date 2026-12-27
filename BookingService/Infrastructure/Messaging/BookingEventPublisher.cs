using BookingService.Configuration;
using BookingService.Entities;
using BookingService.Infrastructure.Data;
using BookingService.Infrastructure.Messaging.Contracts;
using Rebus.Bus;

namespace BookingService.Infrastructure.Messaging;

/// <summary>
/// Сервис для публикации сообщений в RabbitMQ через Rebus.
/// Rebus автоматически устанавливает заголовки и маршрутизирует сообщения.
/// </summary>
public class BookingEventPublisher
{
    private readonly IBus _bus;
    private readonly ILogger<BookingEventPublisher> _logger;
    private readonly ICurrentDateTimeProvider? _dtProvider;
    private readonly BookingDbContext? _dbContext;

    public BookingEventPublisher(IBus bus, ILogger<BookingEventPublisher> logger, BookingDbContext? dbContext = null, ICurrentDateTimeProvider? dtProvider = null)
    {
        _bus = bus;
        _logger = logger;
        _dbContext = dbContext;
        _dtProvider = dtProvider;
    }

    /// <summary>
    /// Публикует команду создания booking job в Catalog Service
    /// </summary>
    public void PublishCreateBookingJob(CreateBookingJobRequest request)
    {
        _logger.LogInformation(
            "Публикация команды CreateBookingJob: requestId={RequestId}, resourceId={ResourceId}, dates={Start} - {End}",
            request.RequestId, request.ResourceId, request.StartDate, request.EndDate);

        _dbContext?.OutboxMessages.Add(OutboxMessage.Create(request, _dtProvider?.UtcNow()));

        _logger.LogInformation("Команда CreateBookingJob сохранена в Outbox");
    }

    /// <summary>
    /// Публикует команду отмены booking job в Catalog Service
    /// </summary>
    public void PublishCancelBookingJob(CancelBookingJobByRequestIdRequest request)
    {
        _logger.LogInformation(
            "Публикация команды CancelBookingJob: requestId={RequestId}",
            request.RequestId);

        _dbContext?.OutboxMessages.Add(OutboxMessage.Create(request, _dtProvider?.UtcNow()));

        _logger.LogInformation("Команда CancelBookingJob сохранена в Outbox");
    }

    public void PublishStatusChanged(BookingStatusChangedEvent @event)
    {
        _logger.LogInformation(
            "Публикация события BookingStatusChangedEvent: bookingId={BookingId}",
            @event.BookingId);
        
        _dbContext?.OutboxMessages.Add(OutboxMessage.Create(@event, _dtProvider?.UtcNow()));
        
        _logger.LogInformation("Событие BookingStatusChangedEvent сохранено в Outbox");
    }
}
