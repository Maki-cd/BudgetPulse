using System.ComponentModel.DataAnnotations;
using BudgetPulse.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BudgetPulse.ViewModels;

public sealed class CentsAttribute : ValidationAttribute
{
    public CentsAttribute() => ErrorMessage = "Use at most two decimal places.";
    public override bool IsValid(object? value) => value is not decimal amount || decimal.Round(amount, 2) == amount;
}

public sealed class CategoryInput
{
    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    [Required, RegularExpression("Income|Expense")]
    public string Type { get; set; } = "Expense";
}

public sealed class MonthlyBudgetInput
{
    [Display(Name = "Expense category"), Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Display(Name = "Monthly spending ceiling"), Range(typeof(decimal), "1", "10000000"), Cents]
    public decimal LimitAmount { get; set; }

    [Range(1, 12)]
    public int Month { get; set; } = DateTime.Today.Month;

    [Range(2020, 2100)]
    public int Year { get; set; } = DateTime.Today.Year;

    [BindNever]
    public List<SelectListItem> Choices { get; set; } = [];
}

public sealed class TransactionInput
{
    [Display(Name = "Category"), Range(1, int.MaxValue, ErrorMessage = "The Category field is required.")]
    public int CategoryId { get; set; }

    [Range(typeof(decimal), "0.01", "10000000"), Cents]
    public decimal Amount { get; set; }

    [DataType(DataType.Date), ValidTransactionDate]
    public DateTime Date { get; set; } = DateTime.Today;

    [Display(Name = "Payment method"), Required, StringLength(50, ErrorMessage = "Payment method cannot exceed 50 characters.")]
    public string PaymentMethod { get; set; } = "Cash";

    [StringLength(200)]
    public string? Notes { get; set; }

    [BindNever]
    public List<SelectListItem> Choices { get; set; } = [];
}