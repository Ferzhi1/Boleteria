using Domain.Ordering.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        // Referencias entre agregados solo por Guid.
        builder.Property(i => i.ConcertId);
        builder.Property(i => i.SeatId);

        builder.OwnsOne(i => i.SeatCoordinate, coordinate =>
        {
            coordinate.Property(c => c.SectionName).HasColumnName("SeatSectionName").HasMaxLength(100).IsRequired();
            coordinate.Property(c => c.Row).HasColumnName("SeatRow").HasMaxLength(10).IsRequired();
            coordinate.Property(c => c.SeatNumber).HasColumnName("SeatNumber");
        });

        builder.OwnsOne(i => i.UnitPrice, price =>
        {
            price.Property(m => m.Amount).HasColumnName("UnitPriceAmount").HasPrecision(18, 2);
            price.Property(m => m.Currency).HasColumnName("UnitPriceCurrency").HasMaxLength(3).IsRequired();
        });
    }
}