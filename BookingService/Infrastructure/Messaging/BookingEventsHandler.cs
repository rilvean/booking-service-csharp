using BookingService.Configuration;
using BookingService.Entities;
using BookingService.Infrastructure.Data;
using BookingService.Infrastructure.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;
using Rebus.Handlers;

namespace BookingService.Infrastructure.Messaging;

/// <summary>
/// Обработчик событий от Catalog Service.
/// Принимает BookingJobConfirmed и BookingJobDenied, делегирует обработку в BookingService.
/// </summary>
public class BookingEventsHandler :
    IHandleMessages<BookingJobConfirmed>,
    IHandleMessages<BookingJobDenied>
{
    private readonly Services.BookingService _bookingService;
    private readonly ILogger<BookingEventsHandler> _logger;
    private readonly BookingDbContext _dbContext;
    private readonly ICurrentDateTimeProvider _dateTimeProvider;

    public BookingEventsHandler(Services.BookingService bookingService,
        ILogger<BookingEventsHandler> logger,
        BookingDbContext dbContext,
        ICurrentDateTimeProvider dateTimeProvider)
    {
        _bookingService = bookingService;
        _logger = logger;
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task Handle(BookingJobConfirmed message)
    {
        if (await _dbContext.ProcessedEvents.AnyAsync(x => x.EventId == message.EventId))
        {
            _logger.LogWarning("Событие уже обработано: eventId={EventId}", message.EventId);
            return;
        }
            
        _logger.LogInformation(
            "Получено событие BookingJobConfirmed: eventId={EventId}, requestId={RequestId}",
            message.EventId, message.RequestId);

        _dbContext.ProcessedEvents.Add(ProcessedEvent.Create(message.EventId, _dateTimeProvider.UtcNow()));

        try
        {
            await _bookingService.HandleBookingJobConfirmed(message.RequestId);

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

    public async Task Handle(BookingJobDenied message)
    {
        if (await _dbContext.ProcessedEvents.AnyAsync(x => x.EventId == message.EventId))
        {
            _logger.LogWarning("Событие уже обработано: eventId={EventId}", message.EventId);
            return;
        }
        
        _logger.LogInformation(
            "Получено событие BookingJobDenied: eventId={EventId}, requestId={RequestId}",
            message.EventId, message.RequestId);

        _dbContext.ProcessedEvents.Add(ProcessedEvent.Create(message.EventId, _dateTimeProvider.UtcNow()));

        try
        {
            await _bookingService.HandleBookingJobDenied(message.RequestId);
            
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
