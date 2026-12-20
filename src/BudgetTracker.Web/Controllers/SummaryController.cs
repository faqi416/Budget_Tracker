using System.Security.Claims;
using BudgetTracker.Web.Services;
using BudgetTracker.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.Web.Controllers;

[Authorize]
public class SummaryController : Controller
{
    private readonly IMonthlySummaryService _monthlySummaryService;

    public SummaryController(IMonthlySummaryService monthlySummaryService)
    {
        _monthlySummaryService = monthlySummaryService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month)
    {
        var today = DateTime.Today;

        var selectedYear = year ?? today.Year;
        var selectedMonth = month ?? today.Month;

        if (selectedYear < 2000 || selectedYear > 2100 || selectedMonth < 1 || selectedMonth > 12)
        {
            selectedYear = today.Year;
            selectedMonth = today.Month;
        }

        var summary = await _monthlySummaryService.GetMonthlySummaryAsync(UserId, selectedYear, selectedMonth);

        var previous = new DateTime(selectedYear, selectedMonth, 1).AddMonths(-1);
        var next = new DateTime(selectedYear, selectedMonth, 1).AddMonths(1);

        var model = new MonthlySummaryViewModel
        {
            Summary = summary,
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            PreviousYear = previous.Year,
            PreviousMonth = previous.Month,
            NextYear = next.Year,
            NextMonth = next.Month
        };

        return View(model);
    }
}