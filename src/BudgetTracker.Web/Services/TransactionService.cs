using BudgetTracker.Web.Data;
using BudgetTracker.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.Web.Services;

public class TransactionService : ITransactionService
{
    private readonly ApplicationDbContext _context;

    public TransactionService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Transaction>> GetAllAsync(string userId, TransactionFilter? filter = null)
    {
        return await BuildFilteredListAsync(userId, filter);
    }

    public async Task<Transaction?> GetByIdAsync(string userId, int id)
    {
        return await _context.Transactions
            .Include(t => t.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }

    public async Task<Transaction> CreateAsync(string userId, Transaction transaction)
    {
        transaction.UserId = userId;
        transaction.CreatedAt = DateTime.UtcNow;
        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();
        return transaction;
    }

    public async Task<bool> UpdateAsync(string userId, Transaction transaction)
    {
        var existing = await _context.Transactions
            .FirstOrDefaultAsync(t => t.Id == transaction.Id && t.UserId == userId);
        if (existing is null)
        {
            return false;
        }

        existing.Description = transaction.Description;
        existing.Amount = transaction.Amount;
        existing.Date = transaction.Date;
        existing.Type = transaction.Type;
        existing.CategoryId = transaction.CategoryId;
        existing.Notes = transaction.Notes;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(string userId, int id)
    {
        var existing = await _context.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (existing is null)
        {
            return false;
        }

        _context.Transactions.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TransactionSummary> GetSummaryAsync(string userId, TransactionFilter? filter = null)
    {
        var transactions = await BuildFilteredListAsync(userId, filter);

        decimal totalIncome = 0m;
        decimal totalExpenses = 0m;

        foreach (var t in transactions)
        {
            if (t.Type == TransactionType.Income)
            {
                totalIncome += t.Amount;
            }
            else
            {
                totalExpenses += t.Amount;
            }
        }

        return new TransactionSummary
        {
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses
        };
    }

    private async Task<IReadOnlyList<Transaction>> BuildFilteredListAsync(string userId, TransactionFilter? filter)
    {
        var query = _context.Transactions
            .Include(t => t.Category)
            .AsNoTracking()
            .Where(t => t.UserId == userId);

        if (filter is not null)
        {
            if (filter.FromDate.HasValue)
            {
                query = query.Where(t => t.Date >= filter.FromDate.Value.Date);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(t => t.Date < filter.ToDate.Value.Date.AddDays(1));
            }

            if (filter.CategoryId.HasValue)
            {
                query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
            }

            if (filter.Type.HasValue)
            {
                query = query.Where(t => t.Type == filter.Type.Value);
            }
        }

        var transactions = await query.ToListAsync();

        if (filter is not null)
        {
            if (filter.MinAmount.HasValue)
            {
                transactions = transactions.Where(t => t.Amount >= filter.MinAmount.Value).ToList();
            }

            if (filter.MaxAmount.HasValue)
            {
                transactions = transactions.Where(t => t.Amount <= filter.MaxAmount.Value).ToList();
            }

            transactions = SortTransactions(transactions, filter);
        }
        else
        {
            transactions = transactions
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToList();
        }

        return transactions;
    }

    private List<Transaction> SortTransactions(List<Transaction> transactions, TransactionFilter filter)
    {
        IOrderedEnumerable<Transaction> ordered;

        switch (filter.SortBy)
        {
            case TransactionSortField.Description:
                ordered = filter.Descending
                    ? transactions.OrderByDescending(t => t.Description)
                    : transactions.OrderBy(t => t.Description);
                break;
            case TransactionSortField.Category:
                ordered = filter.Descending
                    ? transactions.OrderByDescending(t => t.Category is null ? string.Empty : t.Category.Name)
                    : transactions.OrderBy(t => t.Category is null ? string.Empty : t.Category.Name);
                break;
            case TransactionSortField.Type:
                ordered = filter.Descending
                    ? transactions.OrderByDescending(t => t.Type)
                    : transactions.OrderBy(t => t.Type);
                break;
            case TransactionSortField.Amount:
                ordered = filter.Descending
                    ? transactions.OrderByDescending(t => t.Amount)
                    : transactions.OrderBy(t => t.Amount);
                break;
            default:
                ordered = filter.Descending
                    ? transactions.OrderByDescending(t => t.Date)
                    : transactions.OrderBy(t => t.Date);
                break;
        }

        return ordered
            .ThenByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();
    }
}