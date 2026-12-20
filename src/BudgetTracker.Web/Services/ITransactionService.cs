using BudgetTracker.Web.Models;

namespace BudgetTracker.Web.Services;

public interface ITransactionService
{
    Task<IReadOnlyList<Transaction>> GetAllAsync();
    Task<Transaction?> GetByIdAsync(int id);
    Task<Transaction> CreateAsync(Transaction transaction);
    Task<bool> UpdateAsync(Transaction transaction);
    Task<bool> DeleteAsync(int id);
    Task<TransactionSummary> GetSummaryAsync();
}