using Domain.Identity.Entities;
using Domain.ValueObjects;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.UnitTests.Identity;

public class CustomerRepositoryTests
{
    private static readonly DateTime NowUtc = SqliteTestDatabase.NowUtc;

    [Fact]
    public async Task GetByEmailAsync_WithDifferentCasing_ReturnsNormalizedCustomer()
    {
        using var database = new SqliteTestDatabase();
        var customer = Customer.Register(
            "Ada", "Lovelace", Email.Create("ada@concerts.com"), "+52 555 000 0000", NowUtc);

        await using (var context = database.CreateContext())
        {
            await context.Customers.AddAsync(customer);
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var repository = new CustomerRepository(readContext);

        var loaded = await repository.GetByEmailAsync("  ADA@Concerts.COM ");

        Assert.NotNull(loaded);
        Assert.Equal(customer.Id, loaded.Id);
        Assert.True(await repository.ExistsByEmailAsync("ada@concerts.com"));
    }

    [Fact]
    public async Task SaveCustomer_WithDuplicateEmail_ThrowsDbUpdateException()
    {
        using var database = new SqliteTestDatabase();
        var first = Customer.Register(
            "Ada", "Lovelace", Email.Create("ada@concerts.com"), "", NowUtc);
        var second = Customer.Register(
            "Other", "Person", Email.Create("ada@concerts.com"), "", NowUtc);

        await using var context = database.CreateContext();
        await context.Customers.AddAsync(first);
        await context.SaveChangesAsync();

        await context.Customers.AddAsync(second);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }
}