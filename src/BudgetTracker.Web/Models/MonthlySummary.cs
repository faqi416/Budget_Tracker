namespace BudgetTracker.Web.Models;

public class MonthlySummary
{
    public int Year { get; init; }
    public int Month { get; init; }
    public int TransactionCount { get; init; }
    public decimal TotalIncome { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal Balance => TotalIncome - TotalExpenses;
    public IReadOnlyList<CategoryTotal> ExpensesByCategory { get; init; } = Array.Empty<CategoryTotal>();
    public IReadOnlyList<CategoryTotal> IncomeByCategory { get; init; } = Array.Empty<CategoryTotal>();
}