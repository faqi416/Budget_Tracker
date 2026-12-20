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

    public async Task<IReadOnlyList<Transaction>> GetAllAsync()
    {
        return await _context.Transactions
            .Include(t => t.Category)
            .AsNoTracking()
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();
    }

    public async Task<Transaction?> GetByIdAsync(int id)
    {
        return await _context.Transactions
            .Include(t => t.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Transaction> CreateAsync(Transaction transaction)
    {
        transaction.CreatedAt = DateTime.UtcNow;
        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();
        return transaction;
    }

    public async Task<bool> UpdateAsync(Transaction transaction)
    {
        var existing = await _context.Transactions.FirstOrDefaultAsync(t => t.Id == transaction.Id);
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

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Transactions.FirstOrDefaultAsync(t => t.Id == id);
        if (existing is null)
        {
            return false;
        }

        _context.Transactions.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TransactionSummary> GetSummaryAsync()
    {
        var transactions = await _context.Transactions
            .Select(t => new { t.Type, t.Amount })
            .ToListAsync();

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
}