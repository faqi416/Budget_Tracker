using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.Web.Services;

public class MonthlySummaryService : IMonthlySummaryService
{
    private readonly ApplicationDbContext _context;

    public MonthlySummaryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MonthlySummary> GetMonthlySummaryAsync(string userId, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);

        var transactions = await _context.Transactions
            .Include(t => t.Category)
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.Date >= start && t.Date < end)
            .ToListAsync();

        var incomeTransactions = transactions.Where(t => t.Type == TransactionType.Income).ToList();
        var expenseTransactions = transactions.Where(t => t.Type == TransactionType.Expense).ToList();

        decimal totalIncome = incomeTransactions.Sum(t => t.Amount);
        decimal totalExpenses = expenseTransactions.Sum(t => t.Amount);

        return new MonthlySummary
        {
            Year = year,
            Month = month,
            TransactionCount = transactions.Count,
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            IncomeByCategory = GroupByCategory(incomeTransactions, totalIncome),
            ExpensesByCategory = GroupByCategory(expenseTransactions, totalExpenses)
        };
    }

    private IReadOnlyList<CategoryTotal> GroupByCategory(List<Transaction> transactions, decimal total)
    {
        return transactions
            .GroupBy(t => t.Category is null ? string.Empty : t.Category.Name)
            .Select(g => new CategoryTotal(
                g.Key,
                g.Sum(t => t.Amount),
                total == 0 ? 0m : Math.Round(g.Sum(t => t.Amount) / total * 100, 1)))
            .OrderByDescending(c => c.Amount)
            .ThenBy(c => c.CategoryName)
            .ToList();
    }
}