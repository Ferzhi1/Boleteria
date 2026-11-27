using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        // Referencias entre agregados solo por Guid.
        builder.Property(t => t.OrderId);
        builder.Property(t => t.ConcertId);
        builder.Property(t => t.CustomerId);
        builder.Property(t => t.SeatId);

        builder.HasIndex(t => t.CustomerId);

        builder.Property(t => t.SerialNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(t => t.SerialNumber).IsUnique();

        builder.OwnsOne(t => t.SeatCoordinate, coordinate =>
        {
            coordinate.Property(c => c.SectionName).HasColumnName("SeatSectionName").HasMaxLength(100).IsRequired();
            coordinate.Property(c => c.Row).HasColumnName("SeatRow").HasMaxLength(10).IsRequired();
            coordinate.Property(c => c.SeatNumber).HasColumnName("SeatNumber");
        });

        builder.OwnsOne(t => t.PricePaid, price =>
        {
            price.Property(m => m.Amount).HasColumnName("PricePaidAmount").HasPrecision(18, 2);
            price.Property(m => m.Currency).HasColumnName("PricePaidCurrency").HasMaxLength(3).IsRequired();
        });

        builder.Property(t => t.QrCodePayload).HasMaxLength(1000).IsRequired();
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.IssuedAtUtc);
        builder.Property(t => t.CheckedInAtUtc);

        builder.Ignore(t => t.DomainEvents);
    }
}