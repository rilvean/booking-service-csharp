using BookingService.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingService.Infrastructure.Data.Configurations;

public class BookingStatusHistoryConfiguration : IEntityTypeConfiguration<BookingStatusHistory>
{
    public void Configure(EntityTypeBuilder<BookingStatusHistory> builder)
    {
        builder.ToTable("booking_status_history");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();
        
        builder.Property(x => x.BookingId)
            .HasColumnName("booking_id")
            .IsRequired();
        
        builder.Property(x => x.StatusFrom)
            .HasColumnName("status_from")
            .HasConversion<int>()
            .IsRequired(false);
        
        builder.Property(x => x.StatusTo)
            .HasColumnName("status_to")
            .HasConversion<int>()
            .IsRequired();
        
        builder.Property(x => x.ChangedAt)
            .HasColumnName("changed_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        
        builder.HasOne<Booking>()
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.BookingId)
            .HasDatabaseName("idx_booking_status_history_booking_id");
    }
}