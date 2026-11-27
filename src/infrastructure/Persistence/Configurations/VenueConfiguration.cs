using Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.ToTable("Venues");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();

        builder.Property(v => v.Name).HasMaxLength(200).IsRequired();

        builder.OwnsOne(v => v.Address, address =>
        {
            address.Property(a => a.Street).HasColumnName("AddressStreet").HasMaxLength(200).IsRequired();
            address.Property(a => a.City).HasColumnName("AddressCity").HasMaxLength(100).IsRequired();
            address.Property(a => a.Country).HasColumnName("AddressCountry").HasMaxLength(100).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("AddressPostalCode").HasMaxLength(20).IsRequired();
        });

        // Colección privada con backing field _sections; FK sombra en VenueSection.
        builder.HasMany(v => v.Sections)
            .WithOne()
            .HasForeignKey("VenueId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(v => v.Sections).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(v => v.TotalCapacity);
        builder.Ignore(v => v.DomainEvents);
    }
}