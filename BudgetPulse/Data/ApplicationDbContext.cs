using BudgetPulse.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace BudgetPulse.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<MonthlyBudget> MonthlyBudgets { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Seed default categories
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Food & Dining", Type = "Expense" },
                new Category { Id = 2, Name = "Transportation", Type = "Expense" },
                new Category { Id = 3, Name = "Bills & Utilities", Type = "Expense" },
                new Category { Id = 4, Name = "School / Work", Type = "Expense" },
                new Category { Id = 5, Name = "Leisure", Type = "Expense" },
                new Category { Id = 6, Name = "Allowance / Salary", Type = "Income" }
            );
        }
    }
}