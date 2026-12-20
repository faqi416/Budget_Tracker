using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Xunit;

namespace BudgetTracker.Tests;

public class TransactionServiceTests
{
    private const string UserId = "user-1";

    private async Task<ApplicationDbContext> CreateContextWithUserAsync()
    {
        var context = TestHelpers.CreateContext();
        await TestHelpers.AddUserAsync(context, UserId, "user1@example.com");
        return context;
    }

    [Fact]
    public async Task CreateAsync_SavesTransactionAndSetsCreatedAt()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new TransactionService(context);
        var transaction = new Transaction
        {
            Description = "Test income",
            Amount = 5000m,
            Date = DateTime.Today,
            Type = TransactionType.Income,
            CategoryId = 1,
            Notes = "Test note"
        };

        var result = await service.CreateAsync(UserId, transaction);

        Assert.Equal("Test income", result.Description);
        Assert.Equal(5000m, result.Amount);
        Assert.Equal(UserId, result.UserId);
        Assert.NotEqual(default, result.CreatedAt);
        Assert.True(result.Id > 0);
        Assert.InRange(result.CreatedAt, DateTime.UtcNow.AddSeconds(-5), DateTime.UtcNow.AddSeconds(5));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new TransactionService(context);

        var result = await service.GetByIdAsync(UserId, 9999);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_IncludesCategory()
    {
        using var context = await CreateContextWithUserAsync();
        var transaction = new Transaction
        {
            UserId = UserId,
            Description = "Test",
            Amount = 100m,
            Date = DateTime.Today,
            Type = TransactionType.Expense,
            CategoryId = 1
        };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.GetByIdAsync(UserId, transaction.Id);

        Assert.NotNull(result);
        Assert.NotNull(result!.Category);
        Assert.Equal("Salary", result.Category!.Name);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsNewestFirst()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Older", Amount = 10m, Date = new DateTime(2024, 1, 1), Type = TransactionType.Expense, CategoryId = 1 },
            new Transaction { UserId = UserId, Description = "Newer", Amount = 20m, Date = new DateTime(2024, 1, 2), Type = TransactionType.Expense, CategoryId = 1 }
        );
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.GetAllAsync(UserId);

        Assert.Equal(2, result.Count);
        Assert.Equal("Newer", result[0].Description);
        Assert.Equal("Older", result[1].Description);
    }

    [Fact]
    public async Task UpdateAsync_ChangesEditableFields_AndKeepsCreatedAt()
    {
        using var context = await CreateContextWithUserAsync();
        var transaction = new Transaction
        {
            UserId = UserId,
            Description = "Original",
            Amount = 100m,
            Date = DateTime.Today,
            Type = TransactionType.Expense,
            CategoryId = 1
        };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var originalCreatedAt = transaction.CreatedAt;

        var service = new TransactionService(context);
        var updated = new Transaction
        {
            Id = transaction.Id,
            Description = "Updated",
            Amount = 200m,
            Date = DateTime.Today.AddDays(1),
            Type = TransactionType.Income,
            CategoryId = 2,
            Notes = "New note"
        };

        var result = await service.UpdateAsync(UserId, updated);

        Assert.True(result);
        var fetched = await context.Transactions.FindAsync(transaction.Id);
        Assert.Equal("Updated", fetched!.Description);
        Assert.Equal(200m, fetched.Amount);
        Assert.Equal(TransactionType.Income, fetched.Type);
        Assert.Equal(2, fetched.CategoryId);
        Assert.Equal("New note", fetched.Notes);
        Assert.Equal(originalCreatedAt, fetched.CreatedAt);
        Assert.Equal(UserId, fetched.UserId);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_WhenNotFound()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new TransactionService(context);

        var result = await service.UpdateAsync(UserId, new Transaction { Id = 9999 });

        Assert.False(result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTransaction()
    {
        using var context = await CreateContextWithUserAsync();
        var transaction = new Transaction
        {
            UserId = UserId,
            Description = "To delete",
            Amount = 50m,
            Date = DateTime.Today,
            Type = TransactionType.Expense,
            CategoryId = 1
        };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.DeleteAsync(UserId, transaction.Id);

        Assert.True(result);
        Assert.Null(await context.Transactions.FindAsync(transaction.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenNotFound()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new TransactionService(context);

        var result = await service.DeleteAsync(UserId, 9999);

        Assert.False(result);
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesIncomeExpensesAndBalance()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Salary", Amount = 1000m, Date = DateTime.Today, Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = UserId, Description = "Groceries", Amount = 300m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Rent", Amount = 200m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 3 }
        );
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var summary = await service.GetSummaryAsync(UserId);

        Assert.Equal(1000m, summary.TotalIncome);
        Assert.Equal(500m, summary.TotalExpenses);
        Assert.Equal(500m, summary.Balance);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsZeros_WhenNoTransactions()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new TransactionService(context);

        var summary = await service.GetSummaryAsync(UserId);

        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpenses);
        Assert.Equal(0m, summary.Balance);
    }
}