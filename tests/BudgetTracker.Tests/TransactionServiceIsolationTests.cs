using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace BudgetTracker.Tests;

public class TransactionServiceIsolationTests
{
    private const string UserIdA = "user-a";
    private const string UserIdB = "user-b";

    private async Task<ApplicationDbContext> CreateContextWithTwoUsersAsync()
    {
        var context = TestHelpers.CreateContext();
        await TestHelpers.AddUserAsync(context, UserIdA, "usera@example.com");
        await TestHelpers.AddUserAsync(context, UserIdB, "userb@example.com");
        return context;
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyCurrentUsersTransactions()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserIdA, Description = "A's", Amount = 10m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 1 },
            new Transaction { UserId = UserIdB, Description = "B's", Amount = 20m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 1 }
        );
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.GetAllAsync(UserIdA);

        Assert.Single(result);
        Assert.Equal("A's", result[0].Description);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_ForAnotherUsersTransaction()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        var transaction = new Transaction { UserId = UserIdB, Description = "B's", Amount = 20m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 1 };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.GetByIdAsync(UserIdA, transaction.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_ForAnotherUsersTransaction()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        var transaction = new Transaction { UserId = UserIdB, Description = "B's", Amount = 20m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 1 };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.UpdateAsync(UserIdA, new Transaction
        {
            Id = transaction.Id,
            Description = "Hacked",
            Amount = 999m,
            Date = DateTime.Today,
            Type = TransactionType.Income,
            CategoryId = 1
        });

        Assert.False(result);
        var fetched = await context.Transactions.FindAsync(transaction.Id);
        Assert.Equal("B's", fetched!.Description);
        Assert.Equal(20m, fetched.Amount);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_ForAnotherUsersTransaction()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        var transaction = new Transaction { UserId = UserIdB, Description = "B's", Amount = 20m, Date = DateTime.Today, Type = TransactionType.Expense, CategoryId = 1 };
        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var result = await service.DeleteAsync(UserIdA, transaction.Id);

        Assert.False(result);
        Assert.NotNull(await context.Transactions.FindAsync(transaction.Id));
    }

    [Fact]
    public async Task CreateAsync_AssignsUserIdFromParameter_NotFromEntity()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        var service = new TransactionService(context);
        var transaction = new Transaction
        {
            UserId = UserIdB,
            Description = "Test",
            Amount = 10m,
            Date = DateTime.Today,
            Type = TransactionType.Expense,
            CategoryId = 1
        };

        var result = await service.CreateAsync(UserIdA, transaction);

        Assert.Equal(UserIdA, result.UserId);
        var fetched = await context.Transactions.FindAsync(result.Id);
        Assert.Equal(UserIdA, fetched!.UserId);
    }

    [Fact]
    public async Task GetSummaryAsync_OnlyCountsCurrentUsersTransactions()
    {
        using var context = await CreateContextWithTwoUsersAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserIdA, Description = "A's income", Amount = 100m, Date = DateTime.Today, Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = UserIdB, Description = "B's income", Amount = 999m, Date = DateTime.Today, Type = TransactionType.Income, CategoryId = 1 }
        );
        await context.SaveChangesAsync();
        var service = new TransactionService(context);

        var summary = await service.GetSummaryAsync(UserIdA);

        Assert.Equal(100m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpenses);
    }
}