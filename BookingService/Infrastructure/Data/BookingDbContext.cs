using BookingService.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Data;

public class BookingDbContext : DbContext
{
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingStatusHistory> BookingStatusHistories => Set<BookingStatusHistory>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookingDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
    {
        var modifiedBookings = ChangeTracker.Entries<Booking>()
            .Where(x => x.State is EntityState.Modified
                && x.Property(b => b.Status).IsModified)
            .ToList();

        foreach (var booking in modifiedBookings)
        {
            var historyEntry = BookingStatusHistory.Create(
                booking.Entity.Id,
                booking.OriginalValues.GetValue<BookingStatus>(nameof(Booking.Status)),
                booking.CurrentValues.GetValue<BookingStatus>(nameof(Booking.Status)));

            BookingStatusHistories.Add(historyEntry);
        }

        var addedBookings = ChangeTracker.Entries<Booking>()
            .Where(x => x.State is EntityState.Added)
            .ToList();

        if (addedBookings.Count == 0)
            return await base.SaveChangesAsync(cancellationToken);

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await base.SaveChangesAsync(cancellationToken);

            foreach (var booking in addedBookings)
            {
                var historyEntry = BookingStatusHistory.Create(
                    booking.Entity.Id,
                    null,
                    booking.Entity.Status);

                BookingStatusHistories.Add(historyEntry);
            }

            await base.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}