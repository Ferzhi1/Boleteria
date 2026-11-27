using Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class VenueSectionConfiguration : IEntityTypeConfiguration<VenueSection>
{
    public void Configure(EntityTypeBuilder<VenueSection> builder)
    {
        builder.ToTable("VenueSections");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Name).HasMaxLength(100).IsRequired();
        builder.Property(s => s.RowsCount);
        builder.Property(s => s.SeatsPerRow);

        // Propiedad calculada: no se persiste.
        builder.Ignore(s => s.Capacity);
    }
}