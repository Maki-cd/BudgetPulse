using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace BudgetPulse.Models
{
    public class Transaction
    {
        public int Id { get; set; }

        [Required]
        [Range(0.01, 10000000, ErrorMessage = "Amount must be greater than 0.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [ValidTransactionDate]
        public DateTime Date { get; set; } = DateTime.Today;

        [Required]
        [StringLength(50, ErrorMessage = "Payment method cannot exceed 50 characters.")]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Cash"; // Cash, GCash, Maya, Bank

        [StringLength(200)]
        public string? Notes { get; set; }

        // Foreign Key: Category
        [Required(ErrorMessage = "The Category field is required.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Foreign Key: Logged-in User (ASP.NET Identity)
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
    }

    public class ValidTransactionDateAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is DateTime date)
            {
                var minDate = new DateTime(2000, 1, 1);
                var maxDate = DateTime.Today.AddYears(1);

                if (date < minDate || date > maxDate)
                {
                    return new ValidationResult(
                        $"Transaction date must be between {minDate:yyyy-MM-dd} and {maxDate:yyyy-MM-dd}.");
                }
            }

            return ValidationResult.Success;
        }
    }
}