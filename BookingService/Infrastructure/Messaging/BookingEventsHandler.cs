using BookingService.Infrastructure.Messaging.Contracts;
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
    private readonly IdempotentMessageHandler _idempotentMessageHandler;

    public BookingEventsHandler(Services.BookingService bookingService,
        IdempotentMessageHandler idempotentMessageHandler)
    {
        _bookingService = bookingService;
        _idempotentMessageHandler = idempotentMessageHandler;
    }

    public Task Handle(BookingJobConfirmed message)
        => _idempotentMessageHandler.Handle(
            (message.EventId, message.RequestId, nameof(BookingJobConfirmed)),
            () => _bookingService.HandleBookingJobConfirmed(message.RequestId)
        );

    public Task Handle(BookingJobDenied message)
        => _idempotentMessageHandler.Handle(
            (message.EventId, message.RequestId, nameof(BookingJobDenied)),
            () => _bookingService.HandleBookingJobDenied(message.RequestId)
        );
}