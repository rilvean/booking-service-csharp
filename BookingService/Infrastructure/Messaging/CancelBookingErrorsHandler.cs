using BookingService.Infrastructure.Messaging.Contracts;
using Rebus.Handlers;

namespace BookingService.Infrastructure.Messaging;

/// <summary>
/// Обработчик ошибок отмены бронирования из Dead Letter Queue Catalog Service.
/// Вызывается когда Catalog Service не смог обработать CancelBookingJobByRequestIdRequest.
/// </summary>
public class CancelBookingErrorsHandler : IHandleMessages<CancelBookingJobByRequestIdRequest>
{
    private readonly Services.BookingService _bookingService;
    private readonly IdempotentMessageHandler _idempotentMessageHandler;

    public CancelBookingErrorsHandler(Services.BookingService bookingService,
        IdempotentMessageHandler idempotentMessageHandler)
    {
        _bookingService = bookingService;
        _idempotentMessageHandler = idempotentMessageHandler;
    }

    public Task Handle(CancelBookingJobByRequestIdRequest message)
        => _idempotentMessageHandler.Handle(
            (message.EventId, message.RequestId, nameof(CancelBookingJobByRequestIdRequest)),
            () => _bookingService.HandleCancellationError(message.RequestId)
        );
}
