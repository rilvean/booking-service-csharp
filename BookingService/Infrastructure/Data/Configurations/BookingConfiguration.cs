using BookingService.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingService.Infrastructure.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(b => b.Status)
            .HasColumnName("status")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(b => b.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(b => b.ResourceId)
            .HasColumnName("resource_id")
            .IsRequired();

        builder.Property(b => b.BookedFrom)
            .HasColumnName("booked_from")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(b => b.BookedTo)
            .HasColumnName("booked_to")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(b => b.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(b => b.CatalogRequestId)
            .HasColumnName("catalog_request_id")
            .HasColumnType("uuid");

        builder.Property(b => b.CancellationRequestedAt)
            .HasColumnName("cancellation_requested_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.Property(b => b.Version)
            .IsRowVersion();

        builder.Property(b => b.CancellationRetryCount)
            .HasColumnName("cancellation_retry_count")
            .IsRequired();

        builder.HasIndex(b => b.Status)
            .HasDatabaseName("idx_bookings_status");

        builder.HasIndex(b => b.UserId)
            .HasDatabaseName("idx_bookings_user_id");

        builder.HasIndex(b => b.ResourceId)
            .HasDatabaseName("idx_bookings_resource_id");

        builder.HasIndex(b => b.CancellationRequestedAt)
            .HasDatabaseName("idx_bookings_cancellation_pending")
            .HasFilter("status = 4");

        builder.HasIndex(x => x.CatalogRequestId)
            .HasDatabaseName("idx_bookings_catalog_request_id")
            .IsUnique();

        builder.HasIndex(x => new { x.UserId, x.Status })
            .HasDatabaseName("idx_bookings_user_id_status");

        builder.HasIndex(x => new { x.ResourceId, x.BookedFrom, x.BookedTo })
            .HasDatabaseName("idx_bookings_resource_id_dates");
        
        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("idx_bookings_created_at")
            .IsDescending();
    }
}