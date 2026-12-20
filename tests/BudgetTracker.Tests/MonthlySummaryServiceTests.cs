using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace BudgetTracker.Tests;

public class MonthlySummaryServiceTests
{
    private const string UserId = "user-1";

    private async Task<ApplicationDbContext> CreateContextWithUserAsync()
    {
        var context = TestHelpers.CreateContext();
        await TestHelpers.AddUserAsync(context, UserId, "user1@example.com");
        return context;
    }

    [Fact]
    public async Task GetMonthlySummary_TotalsOnlyThatMonth()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "First day", Amount = 100m, Date = new DateTime(2024, 1, 1), Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = UserId, Description = "Last day", Amount = 50m, Date = new DateTime(2024, 1, 31), Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Previous month", Amount = 999m, Date = new DateTime(2023, 12, 31), Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = UserId, Description = "Next month", Amount = 999m, Date = new DateTime(2024, 2, 1), Type = TransactionType.Income, CategoryId = 1 }
        );
        await context.SaveChangesAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(2, summary.TransactionCount);
        Assert.Equal(100m, summary.TotalIncome);
        Assert.Equal(50m, summary.TotalExpenses);
    }

    [Fact]
    public async Task GetMonthlySummary_GroupsExpensesByCategory()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Groceries A", Amount = 30m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Groceries B", Amount = 20m, Date = new DateTime(2024, 1, 11), Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Rent", Amount = 500m, Date = new DateTime(2024, 1, 12), Type = TransactionType.Expense, CategoryId = 3 }
        );
        await context.SaveChangesAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(2, summary.ExpensesByCategory.Count);
        Assert.Equal(500m, summary.ExpensesByCategory[0].Amount);
        Assert.Equal("Rent", summary.ExpensesByCategory[0].CategoryName);
        Assert.Equal(50m, summary.ExpensesByCategory[1].Amount);
        Assert.Equal("Groceries", summary.ExpensesByCategory[1].CategoryName);
    }

    [Fact]
    public async Task GetMonthlySummary_CalculatesPercentages()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Rent", Amount = 75m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Expense, CategoryId = 3 },
            new Transaction { UserId = UserId, Description = "Groceries", Amount = 25m, Date = new DateTime(2024, 1, 11), Type = TransactionType.Expense, CategoryId = 2 }
        );
        await context.SaveChangesAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(75.0m, summary.ExpensesByCategory[0].Percentage);
        Assert.Equal(25.0m, summary.ExpensesByCategory[1].Percentage);
    }

    [Fact]
    public async Task GetMonthlySummary_ReturnsZerosAndEmptyLists_WhenNoTransactions()
    {
        using var context = await CreateContextWithUserAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(0, summary.TransactionCount);
        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpenses);
        Assert.Empty(summary.IncomeByCategory);
        Assert.Empty(summary.ExpensesByCategory);
    }

    [Fact]
    public async Task GetMonthlySummary_ExcludesOtherUsersTransactions()
    {
        using var context = await CreateContextWithUserAsync();
        await TestHelpers.AddUserAsync(context, "user-b", "userb@example.com");
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Mine", Amount = 100m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = "user-b", Description = "Theirs", Amount = 999m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Income, CategoryId = 1 }
        );
        await context.SaveChangesAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(1, summary.TransactionCount);
        Assert.Equal(100m, summary.TotalIncome);
    }

    [Fact]
    public async Task GetMonthlySummary_OrdersCategoriesByAmountDescending()
    {
        using var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Small", Amount = 10m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Expense, CategoryId = 6 },
            new Transaction { UserId = UserId, Description = "Medium", Amount = 50m, Date = new DateTime(2024, 1, 11), Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Large", Amount = 100m, Date = new DateTime(2024, 1, 12), Type = TransactionType.Expense, CategoryId = 3 }
        );
        await context.SaveChangesAsync();
        var service = new MonthlySummaryService(context);

        var summary = await service.GetMonthlySummaryAsync(UserId, 2024, 1);

        Assert.Equal(3, summary.ExpensesByCategory.Count);
        Assert.Equal(100m, summary.ExpensesByCategory[0].Amount);
        Assert.Equal(50m, summary.ExpensesByCategory[1].Amount);
        Assert.Equal(10m, summary.ExpensesByCategory[2].Amount);
    }
}