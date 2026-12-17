using BookingService.Configuration;
using BookingService.Entities;
using BookingService.Infrastructure.Data;
using BookingService.Infrastructure.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace BookingService.Infrastructure.Messaging;

/// <summary>
/// Обработчик ошибок отмены бронирования из Dead Letter Queue Catalog Service.
/// Вызывается когда Catalog Service не смог обработать CancelBookingJobByRequestIdRequest.
/// </summary>
public class CancelBookingErrorsHandler : IHandleMessages<CancelBookingJobByRequestIdRequest>
{
    private readonly Services.BookingService _bookingService;
    private readonly ILogger<CancelBookingErrorsHandler> _logger;
    private readonly BookingDbContext _dbContext;
    private readonly ICurrentDateTimeProvider _dateTimeProvider;

    public CancelBookingErrorsHandler(Services.BookingService bookingService,
        ILogger<CancelBookingErrorsHandler> logger,
        BookingDbContext dbContext,
        ICurrentDateTimeProvider dateTimeProvider)
    {
        _bookingService = bookingService;
        _logger = logger;
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task Handle(CancelBookingJobByRequestIdRequest message)
    {
        if (await _dbContext.ProcessedEvents.AnyAsync(x => x.EventId == message.EventId))
        {
            _logger.LogWarning("Событие уже обработано: eventId={EventId}", message.EventId);
            return;
        }
        
        _logger.LogInformation(
            "Получено событие CancelBookingJobByRequestId: eventId={EventId}, requestId={RequestId}",
            message.EventId, message.RequestId);

        _dbContext.ProcessedEvents.Add(ProcessedEvent.Create(message.EventId, _dateTimeProvider.UtcNow()));
        
        try
        {
            await _bookingService.HandleCancellationError(message.RequestId);
                
            if (_dbContext.ChangeTracker.HasChanges())
                await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException e)
        {
            _logger.LogWarning("Событие уже обработано параллельно: eventId={EventId}", message.EventId);
            _dbContext.ChangeTracker.Clear();
        }
        catch
        {
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
