using Domain.Common;
using Domain.ValueObjects;

namespace Domain.Catalog.Entities;

public sealed class TicketTier : Entity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public Money Price { get; private set; } = default!;
    public int AllocatedCapacity { get; private set; }
    public int SoldCount { get; private set; }
    public int RemainingCapacity => AllocatedCapacity - SoldCount;

    private TicketTier()
    {
    }

    private TicketTier(Guid id, string name, Money price, int allocatedCapacity) : base(id)
    {
        Name = name;
        Price = price;
        AllocatedCapacity = allocatedCapacity;
        SoldCount = 0;
    }

    public static TicketTier Create(string name, Money price, int allocatedCapacity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("El nombre de la categoría de boleto (Tier) es obligatorio.", "tier_name_required");
        }

        ArgumentNullException.ThrowIfNull(price);

        if (allocatedCapacity <= 0)
        {
            throw new DomainException("La capacidad asignada a la categoría debe ser mayor que cero.", "invalid_tier_capacity");
        }

        return new TicketTier(Guid.NewGuid(), name.Trim(), price, allocatedCapacity);
    }

    public bool HasAvailableQuota(int quantity) => quantity > 0 && RemainingCapacity >= quantity;

    public void RegisterSale(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("La cantidad de boletos vendidos debe ser mayor que cero.", "invalid_ticket_quantity");
        }

        if (!HasAvailableQuota(quantity))
        {
            throw new DomainException($"No hay cupo suficiente en la categoría '{Name}'.", "tier_quota_exceeded");
        }

        SoldCount += quantity;
    }
}
