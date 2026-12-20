using BudgetTracker.Web.Models;
using BudgetTracker.Web.Services;
using BudgetTracker.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BudgetTracker.Web.Controllers;

public class TransactionsController : Controller
{
    private readonly ITransactionService _transactionService;
    private readonly ICategoryService _categoryService;

    public TransactionsController(ITransactionService transactionService, ICategoryService categoryService)
    {
        _transactionService = transactionService;
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var transactions = await _transactionService.GetAllAsync();
        var summary = await _transactionService.GetSummaryAsync();
        var model = new TransactionListViewModel
        {
            Transactions = transactions,
            TotalIncome = summary.TotalIncome,
            TotalExpenses = summary.TotalExpenses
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

        var transaction = await _transactionService.GetByIdAsync(id.Value);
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
        await _transactionService.CreateAsync(transaction);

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

        var transaction = await _transactionService.GetByIdAsync(id.Value);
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

        var success = await _transactionService.UpdateAsync(ToEntity(vm));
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

        var transaction = await _transactionService.GetByIdAsync(id.Value);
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
        var success = await _transactionService.DeleteAsync(id);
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