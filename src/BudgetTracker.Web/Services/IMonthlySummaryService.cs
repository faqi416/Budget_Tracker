using BudgetTracker.Web.Models;

namespace BudgetTracker.Web.Services;

public interface IMonthlySummaryService
{
    Task<MonthlySummary> GetMonthlySummaryAsync(string userId, int year, int month);
}