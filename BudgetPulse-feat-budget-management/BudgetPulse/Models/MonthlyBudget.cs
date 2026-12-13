using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace BudgetPulse.Models
{
    public class MonthlyBudget
    {
        public int Id { get; set; }

        [Required]
        [Range(1, 10000000, ErrorMessage = "Spending ceiling must be at least 1.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monthly Spending Ceiling")] // Clarifies label
        public decimal LimitAmount { get; set; }


        [Required]
        [Range(1, 12)]
        public int Month { get; set; } = DateTime.Now.Month;

        [Required]
        [Range(2020, 2100)]
        public int Year { get; set; } = DateTime.Now.Year;

        // Foreign Key: Category
        [Required]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Foreign Key: Logged-in User
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
    }
}