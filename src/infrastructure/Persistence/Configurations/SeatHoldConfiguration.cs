using Domain.Ticketing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class SeatHoldConfiguration : IEntityTypeConfiguration<SeatHold>
{
    public void Configure(EntityTypeBuilder<SeatHold> builder)
    {
        builder.ToTable("SeatHolds");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();

        // Referencias entre agregados solo por Guid.
        builder.Property(h => h.ConcertId);
        builder.Property(h => h.CustomerId);
        builder.Property(h => h.CreatedAtUtc);
        builder.Property(h => h.ExpiresAtUtc);

        builder.Property(h => h.Status).HasConversion<string>().HasMaxLength(20);

        // Consulta de expiración: Status Active + ExpiresAtUtc <= ahora.
        builder.HasIndex(h => new { h.Status, h.ExpiresAtUtc });

        // Colección primitiva de Guid sobre el backing field _seatIds.
        // EF Core la persiste como JSON en Sqlite. La propiedad pública SeatIds
        // (IReadOnlyCollection, solo lectura) se ignora; el campo es la fuente.
        builder.Ignore(h => h.SeatIds);
        builder.PrimitiveCollection<List<Guid>>("_seatIds")
            .HasColumnName("SeatIds");

        builder.Ignore(h => h.DomainEvents);
    }
}