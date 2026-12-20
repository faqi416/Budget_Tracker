using BudgetTracker.Web.Models;

namespace BudgetTracker.Web.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> GetAllAsync();
    Task<bool> ExistsAsync(int id);
}