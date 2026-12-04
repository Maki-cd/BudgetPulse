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
        public DateTime Date { get; set; } = DateTime.Today;

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "Cash"; // Cash, GCash, Maya, Bank

        [StringLength(200)]
        public string? Notes { get; set; }

        // Foreign Key: Category
        [Required]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Foreign Key: Logged-in User (ASP.NET Identity)
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }
    }
}