using BudgetTracker.Web.Models;

namespace BudgetTracker.Web.Services;

public interface ITransactionService
{
    Task<IReadOnlyList<Transaction>> GetAllAsync(string userId, TransactionFilter? filter = null);
    Task<Transaction?> GetByIdAsync(string userId, int id);
    Task<Transaction> CreateAsync(string userId, Transaction transaction);
    Task<bool> UpdateAsync(string userId, Transaction transaction);
    Task<bool> DeleteAsync(string userId, int id);
    Task<TransactionSummary> GetSummaryAsync(string userId, TransactionFilter? filter = null);
}