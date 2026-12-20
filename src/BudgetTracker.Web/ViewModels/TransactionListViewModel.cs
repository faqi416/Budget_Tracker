namespace BudgetTracker.Web.ViewModels;

using BudgetTracker.Web.Models;
using System.Collections.Generic;

public class TransactionListViewModel
{
    public IReadOnlyList<Transaction> Transactions { get; set; } = new List<Transaction>();
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal Balance => TotalIncome - TotalExpenses;
}