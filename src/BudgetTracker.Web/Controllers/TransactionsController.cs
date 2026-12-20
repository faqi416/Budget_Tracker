using System.Security.Claims;
using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using BudgetTracker.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BudgetTracker.Web.Controllers;

[Authorize]
public class TransactionsController : Controller
{
    private readonly ITransactionService _transactionService;
    private readonly ICategoryService _categoryService;

    public TransactionsController(ITransactionService transactionService, ICategoryService categoryService)
    {
        _transactionService = transactionService;
        _categoryService = categoryService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] TransactionFilter filter)
    {
        ValidateFilter(filter);

        var transactions = await _transactionService.GetAllAsync(UserId, filter);
        var summary = await _transactionService.GetSummaryAsync(UserId, filter);

        var model = new TransactionListViewModel
        {
            Transactions = transactions,
            TotalIncome = summary.TotalIncome,
            TotalExpenses = summary.TotalExpenses,
            Filter = filter,
            Categories = await BuildCategoryListAsync(),
            ResultCount = transactions.Count
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var transaction = await _transactionService.GetByIdAsync(UserId, id.Value);
        if (transaction == null)
        {
            return NotFound();
        }

        return View(transaction);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new TransactionFormViewModel
        {
            Date = DateTime.Today,
            Type = TransactionType.Expense
        };
        await PopulateCategoriesAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TransactionFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(vm);
            return View(vm);
        }

        if (!await _categoryService.ExistsAsync(vm.CategoryId))
        {
            ModelState.AddModelError("CategoryId", "Selected category does not exist.");
            await PopulateCategoriesAsync(vm);
            return View(vm);
        }

        var transaction = ToEntity(vm);
        await _transactionService.CreateAsync(UserId, transaction);

        TempData["Success"] = "Transaction added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var transaction = await _transactionService.GetByIdAsync(UserId, id.Value);
        if (transaction == null)
        {
            return NotFound();
        }

        var vm = ToFormViewModel(transaction);
        await PopulateCategoriesAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TransactionFormViewModel vm)
    {
        if (id != vm.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(vm);
            return View(vm);
        }

        if (!await _categoryService.ExistsAsync(vm.CategoryId))
        {
            ModelState.AddModelError("CategoryId", "Selected category does not exist.");
            await PopulateCategoriesAsync(vm);
            return View(vm);
        }

        var success = await _transactionService.UpdateAsync(UserId, ToEntity(vm));
        if (!success)
        {
            return NotFound();
        }

        TempData["Success"] = "Transaction updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var transaction = await _transactionService.GetByIdAsync(UserId, id.Value);
        if (transaction == null)
        {
            return NotFound();
        }

        return View(transaction);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var success = await _transactionService.DeleteAsync(UserId, id);
        if (!success)
        {
            return NotFound();
        }

        TempData["Success"] = "Transaction deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync(TransactionFormViewModel vm)
    {
        var categories = await _categoryService.GetAllAsync();
        vm.Categories = new List<SelectListItem>();
        foreach (var c in categories)
        {
            vm.Categories.Add(new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
        }
    }

    private async Task<List<SelectListItem>> BuildCategoryListAsync()
    {
        var categories = await _categoryService.GetAllAsync();
        var list = new List<SelectListItem>();
        foreach (var c in categories)
        {
            list.Add(new SelectListItem { Value = c.Id.ToString(), Text = c.Name });
        }
        return list;
    }

    private void ValidateFilter(TransactionFilter filter)
    {
        if (filter.FromDate.HasValue && filter.ToDate.HasValue && filter.FromDate.Value > filter.ToDate.Value)
        {
            ModelState.AddModelError(string.Empty, "From date must be on or before To date.");
            filter.FromDate = null;
            filter.ToDate = null;
        }

        if (filter.MinAmount.HasValue && filter.MaxAmount.HasValue && filter.MinAmount.Value > filter.MaxAmount.Value)
        {
            ModelState.AddModelError(string.Empty, "Minimum amount must not exceed maximum amount.");
            filter.MinAmount = null;
            filter.MaxAmount = null;
        }

        if (filter.MinAmount.HasValue && filter.MinAmount.Value < 0)
        {
            ModelState.AddModelError(string.Empty, "Minimum amount must not be negative.");
            filter.MinAmount = null;
        }

        if (filter.MaxAmount.HasValue && filter.MaxAmount.Value < 0)
        {
            ModelState.AddModelError(string.Empty, "Maximum amount must not be negative.");
            filter.MaxAmount = null;
        }
    }

    private Transaction ToEntity(TransactionFormViewModel vm)
    {
        return new Transaction
        {
            Id = vm.Id,
            Description = vm.Description,
            Amount = vm.Amount,
            Date = vm.Date,
            Type = vm.Type,
            CategoryId = vm.CategoryId,
            Notes = vm.Notes
        };
    }

    private TransactionFormViewModel ToFormViewModel(Transaction transaction)
    {
        return new TransactionFormViewModel
        {
            Id = transaction.Id,
            Description = transaction.Description,
            Amount = transaction.Amount,
            Date = transaction.Date,
            Type = transaction.Type,
            CategoryId = transaction.CategoryId,
            Notes = transaction.Notes
        };
    }
}