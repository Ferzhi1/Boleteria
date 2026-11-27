using Domain.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.LastName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(c => c.IsActive);
        builder.Property(c => c.CreatedAtUtc);

        // Email (Value Object) como owned type; el valor ya viene normalizado
        // en minúsculas desde Email.Create. Índice único sobre la columna.
        builder.OwnsOne(c => c.Email, email =>
        {
            email.Property(e => e.Value).HasColumnName("Email").HasMaxLength(256).IsRequired();
            email.HasIndex(e => e.Value).IsUnique();
        });

        builder.Ignore(c => c.FullName);
        builder.Ignore(c => c.DomainEvents);
    }
}