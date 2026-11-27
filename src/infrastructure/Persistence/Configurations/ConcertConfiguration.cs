using Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ConcertConfiguration : IEntityTypeConfiguration<Concert>
{
    public void Configure(EntityTypeBuilder<Concert> builder)
    {
        builder.ToTable("Concerts");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Title).HasMaxLength(200).IsRequired();
        builder.Property(c => c.ArtistName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.EventDateUtc);
        builder.Property(c => c.CancellationReason).HasMaxLength(500);

        // Enum persistido como texto legible.
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        // Referencia entre agregados solo por Guid (sin FK navegable hacia Venue).
        builder.Property(c => c.VenueId);
        builder.HasIndex(c => c.VenueId);
        builder.HasIndex(c => c.EventDateUtc);

        // Colección privada con backing field _ticketTiers; FK sombra en TicketTier.
        builder.HasMany(c => c.TicketTiers)
            .WithOne()
            .HasForeignKey("ConcertId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.TicketTiers).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(c => c.DomainEvents);
    }
}