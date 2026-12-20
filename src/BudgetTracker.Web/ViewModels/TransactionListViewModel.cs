namespace BudgetTracker.Web.ViewModels;

using BudgetTracker.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

public class TransactionListViewModel
{
    public IReadOnlyList<Transaction> Transactions { get; set; } = new List<Transaction>();
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal Balance => TotalIncome - TotalExpenses;
    public TransactionFilter Filter { get; set; } = new TransactionFilter();
    public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    public int ResultCount { get; set; }
}