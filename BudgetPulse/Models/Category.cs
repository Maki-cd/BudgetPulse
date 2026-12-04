using System.ComponentModel.DataAnnotations;

namespace BudgetPulse.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string Type { get; set; } = "Expense"; // "Expense" or "Income"
    }
}