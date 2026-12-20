namespace BudgetTracker.Web.Models;

public enum TransactionSortField
{
    Date,
    Description,
    Category,
    Type,
    Amount
}

public class TransactionFilter
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? CategoryId { get; set; }
    public TransactionType? Type { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public TransactionSortField SortBy { get; set; } = TransactionSortField.Date;
    public bool Descending { get; set; } = true;

    public bool HasActiveFilters =>
        FromDate.HasValue || ToDate.HasValue || CategoryId.HasValue ||
        Type.HasValue || MinAmount.HasValue || MaxAmount.HasValue;
}