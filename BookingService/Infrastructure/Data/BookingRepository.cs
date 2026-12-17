using BookingService.Dto.Response;
using BookingService.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Data;

/// <summary>
/// Репозиторий для работы с бронированиями через EF Core
/// </summary>
public class BookingRepository
{
    private readonly BookingDbContext _context;

    public BookingRepository(BookingDbContext context)
    {
        _context = context;
    }

    public async Task<Booking?> FindByIdAsync(long id)
        => await _context.Bookings.FindAsync(id);

    public async Task<Booking?> FindByCatalogRequestIdAsync(Guid catalogRequestId)
        => await _context.Bookings.FirstOrDefaultAsync(b => b.CatalogRequestId == catalogRequestId);

    /// <summary>
    /// Найти бронирования по опциональным фильтрам с пагинацией
    /// </summary>
    public async Task<List<Booking>> FindByFilterAsync(
        long? userId,
        long? resourceId,
        BookingStatus? status,
        int pageNumber,
        int pageSize)
    {
        var query = _context.Bookings.AsQueryable();

        if (userId.HasValue)
            query = query.Where(b => b.UserId == userId.Value);

        if (resourceId.HasValue)
            query = query.Where(b => b.ResourceId == resourceId.Value);

        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);

        return await query
            .Skip(pageNumber * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    /// <summary>
    /// Получить только статус бронирования по ID
    /// </summary>
    public async Task<BookingStatus?> FindStatusByIdAsync(long id)
        => await _context.Bookings
            .Where(b => b.Id == id)
            .Select(b => (BookingStatus?)b.Status)
            .FirstOrDefaultAsync();

    public async Task SaveAsync(Booking booking)
    {
        if (booking.Id == 0)
            _context.Bookings.Add(booking);

        await _context.SaveChangesAsync();
    }

    public Task<int> SaveAsync()
        => _context.SaveChangesAsync();

    public async Task<StatisticsResponse> GetStatisticsAsync()
    {
        var byStatus = await _context.Bookings
            .AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new StatusCount
            {
                Status = g.Key,
                Count = g.Count(),
            })
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        var topResources = await _context.Bookings
            .AsNoTracking()
            .GroupBy(x => x.ResourceId)
            .Select(g => new ResourceCount
            {
                ResourceId = g.Key,
                BookingCount = g.Count(),
            })
            .OrderByDescending(x => x.BookingCount)
            .ThenBy(x => x.ResourceId)
            .Take(5)
            .ToListAsync();

        var totalCount = await _context.Bookings.CountAsync();

        return new StatisticsResponse
        {
            TotalCount = totalCount,
            ByStatus = byStatus,
            TopResources = topResources,
        };
    }

    public Task<List<Booking>> FindStuckCancellationsAsync(DateTimeOffset cancellationRequestedBefore) 
        => _context.Bookings
                .Where(x => x.Status == BookingStatus.CancellationPending)
                .Where(x => cancellationRequestedBefore >= x.CancellationRequestedAt)
                .ToListAsync();

    public Task<List<BookingStatusHistory>> GetBookingHistoryAsync(long bookingId)
        => _context.BookingStatusHistories
            .AsNoTracking()
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.ChangedAt)
            .ToListAsync();
    
    public Task<bool> IsProcessedEvent(Guid eventId)
        => _context.ProcessedEvents.AnyAsync(x => x.EventId == eventId);
    
    public void AddProcessedEvent(ProcessedEvent @event)
        => _context.ProcessedEvents.Add(@event);
    
    public bool HasChanges()
        => _context.ChangeTracker.HasChanges();
    
    public void ClearContext()
        => _context.ChangeTracker.Clear();
}