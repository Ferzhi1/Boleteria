using Application.Interfaces.Identity;
using Domain.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public sealed class CustomerRepository(ConcertTicketingDbContext context) : ICustomerRepository
{
    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Customers
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(email);
        return await context.Customers
            .FirstOrDefaultAsync(c => c.Email.Value == normalized, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(email);
        return await context.Customers
            .AnyAsync(c => c.Email.Value == normalized, cancellationToken);
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        await context.Customers.AddAsync(customer, cancellationToken);
    }

    public void Update(Customer customer) => context.UpdateIfDetached(customer);

    // Email.Create normaliza a minúsculas; las consultas comparan el valor normalizado.
    private static string Normalize(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}