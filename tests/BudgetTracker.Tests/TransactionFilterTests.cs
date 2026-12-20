using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace BudgetTracker.Tests;

public class TransactionFilterTests
{
    private const string UserId = "user-1";

    private async Task<ApplicationDbContext> CreateContextWithUserAsync()
    {
        var context = TestHelpers.CreateContext();
        await TestHelpers.AddUserAsync(context, UserId, "user1@example.com");
        return context;
    }

    private async Task<ApplicationDbContext> CreateContextWithDataAsync()
    {
        var context = await CreateContextWithUserAsync();
        context.Transactions.AddRange(
            new Transaction { UserId = UserId, Description = "Rent", Amount = 1000m, Date = new DateTime(2024, 1, 5), Type = TransactionType.Expense, CategoryId = 3 },
            new Transaction { UserId = UserId, Description = "Salary", Amount = 3000m, Date = new DateTime(2024, 1, 10), Type = TransactionType.Income, CategoryId = 1 },
            new Transaction { UserId = UserId, Description = "Groceries", Amount = 150m, Date = new DateTime(2024, 1, 15), Type = TransactionType.Expense, CategoryId = 2 },
            new Transaction { UserId = UserId, Description = "Dining", Amount = 12.50m, Date = new DateTime(2024, 2, 1), Type = TransactionType.Expense, CategoryId = 6 }
        );
        await context.SaveChangesAsync();
        return context;
    }

    [Fact]
    public async Task FilterByDateRange_IsInclusiveOnBothEnds()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter
        {
            FromDate = new DateTime(2024, 1, 5),
            ToDate = new DateTime(2024, 1, 10)
        };

        var result = await service.GetAllAsync(UserId, filter);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, t => t.Description == "Rent");
        Assert.Contains(result, t => t.Description == "Salary");
    }

    [Fact]
    public async Task FilterByCategory_ReturnsOnlyThatCategory()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter { CategoryId = 3 };

        var result = await service.GetAllAsync(UserId, filter);

        Assert.Single(result);
        Assert.Equal("Rent", result[0].Description);
    }

    [Fact]
    public async Task FilterByType_ReturnsOnlyIncomeOrExpense()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter { Type = TransactionType.Income };

        var result = await service.GetAllAsync(UserId, filter);

        Assert.Single(result);
        Assert.Equal("Salary", result[0].Description);
    }

    [Fact]
    public async Task FilterByAmountRange_ReturnsMatchingTransactions()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter { MinAmount = 10m, MaxAmount = 200m };

        var result = await service.GetAllAsync(UserId, filter);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, t => t.Description == "Groceries");
        Assert.Contains(result, t => t.Description == "Dining");
    }

    [Fact]
    public async Task SortByAmount_AscendingAndDescending()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);

        var ascending = await service.GetAllAsync(UserId, new TransactionFilter { SortBy = TransactionSortField.Amount, Descending = false });
        var descending = await service.GetAllAsync(UserId, new TransactionFilter { SortBy = TransactionSortField.Amount, Descending = true });

        Assert.Equal("Dining", ascending[0].Description);
        Assert.Equal("Salary", descending[0].Description);
    }

    [Fact]
    public async Task SortByCategory_OrdersByCategoryName()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);

        var ascending = await service.GetAllAsync(UserId, new TransactionFilter { SortBy = TransactionSortField.Category, Descending = false });

        Assert.Equal("Dining Out", ascending[0].Category!.Name);
        Assert.Equal("Salary", ascending[^1].Category!.Name);
    }

    [Fact]
    public async Task SortByDescription_OrdersAlphabetically()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);

        var ascending = await service.GetAllAsync(UserId, new TransactionFilter { SortBy = TransactionSortField.Description, Descending = false });

        Assert.Equal("Dining", ascending[0].Description);
        Assert.Equal("Salary", ascending[^1].Description);
    }

    [Fact]
    public async Task CombinedFilters_ApplyTogether()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter
        {
            FromDate = new DateTime(2024, 1, 1),
            ToDate = new DateTime(2024, 1, 31),
            Type = TransactionType.Expense,
            MinAmount = 100m
        };

        var result = await service.GetAllAsync(UserId, filter);

        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Equal(TransactionType.Expense, t.Type));
        Assert.All(result, t => Assert.True(t.Amount >= 100m));
        Assert.All(result, t => Assert.True(t.Date.Year == 2024 && t.Date.Month == 1));
    }

    [Fact]
    public async Task GetSummaryAsync_WithFilter_MatchesFilteredList()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);
        var filter = new TransactionFilter { Type = TransactionType.Expense };

        var summary = await service.GetSummaryAsync(UserId, filter);

        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(1162.50m, summary.TotalExpenses);
    }

    [Fact]
    public async Task NullFilter_BehavesLikeSprint1_NewestFirst()
    {
        using var context = await CreateContextWithDataAsync();
        var service = new TransactionService(context);

        var result = await service.GetAllAsync(UserId, null);

        Assert.Equal(4, result.Count);
        Assert.Equal("Dining", result[0].Description);
    }
}