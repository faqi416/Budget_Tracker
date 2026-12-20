namespace BudgetTracker.Web.ViewModels;

using BudgetTracker.Web.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

public class TransactionFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter a description.")]
    [StringLength(100)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter an amount.")]
    [Range(0.01, 999999999.99, ErrorMessage = "Amount must be between 0.01 and 999,999,999.99.")]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Please choose a date.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime Date { get; set; }

    [Required(ErrorMessage = "Please choose a type.")]
    public TransactionType Type { get; set; }

    [Required(ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
}