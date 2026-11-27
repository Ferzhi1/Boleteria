using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ConcertSeatConfiguration : IEntityTypeConfiguration<ConcertSeat>
{
    public void Configure(EntityTypeBuilder<ConcertSeat> builder)
    {
        builder.ToTable("ConcertSeats");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        // Referencias entre agregados solo por Guid (sin FK navegacionales).
        builder.Property(s => s.ConcertId);
        builder.Property(s => s.TicketTierId);
        builder.Property(s => s.CurrentHoldId);

        builder.HasIndex(s => s.ConcertId);

        builder.OwnsOne(s => s.Coordinate, coordinate =>
        {
            coordinate.Property(c => c.SectionName).HasColumnName("SectionName").HasMaxLength(100).IsRequired();
            coordinate.Property(c => c.Row).HasColumnName("Row").HasMaxLength(10).IsRequired();
            coordinate.Property(c => c.SeatNumber).HasColumnName("SeatNumber");
        });

        builder.OwnsOne(s => s.Price, price =>
        {
            price.Property(m => m.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            price.Property(m => m.Currency).HasColumnName("PriceCurrency").HasMaxLength(3).IsRequired();
        });

        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        // Token de concurrencia optimista gestionado por el dominio (Version++).
        // Sqlite no soporta rowversion, por eso IsConcurrencyToken y no IsRowVersion.
        builder.Property(s => s.Version).IsConcurrencyToken();

        builder.Ignore(s => s.DomainEvents);
    }
}