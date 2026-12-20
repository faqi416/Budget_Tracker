namespace BudgetTracker.Web.Models;

public class TransactionSummary
{
    public decimal TotalIncome { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal Balance => TotalIncome - TotalExpenses;
}