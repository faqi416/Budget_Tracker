using BudgetTracker.Web.Models;

namespace BudgetTracker.Web.ViewModels;

public class MonthlySummaryViewModel
{
    public MonthlySummary Summary { get; set; } = new MonthlySummary();
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public int PreviousYear { get; set; }
    public int PreviousMonth { get; set; }
    public int NextYear { get; set; }
    public int NextMonth { get; set; }
}