using BudgetPulse.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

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

            var category = builder.Entity<Category>();
            category.HasOne<IdentityUser>().WithMany().HasForeignKey(c => c.UserId);
            category.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
            category.ToTable(t => t.HasCheckConstraint("CK_Category_Type", "[Type] IN ('Income','Expense')"));

            var transaction = builder.Entity<Transaction>();
            transaction.HasOne(t => t.Category).WithMany()
                .HasForeignKey(t => new { t.UserId, t.CategoryId })
                .HasPrincipalKey(c => new { c.UserId, c.Id }).OnDelete(DeleteBehavior.Restrict);
            transaction.HasIndex(t => new { t.UserId, t.Date });
            transaction.ToTable(t => t.HasCheckConstraint("CK_Transaction_Amount", "[Amount] BETWEEN 0.01 AND 10000000"));

            var budget = builder.Entity<MonthlyBudget>();
            budget.HasOne(b => b.Category).WithMany()
                .HasForeignKey(b => new { b.UserId, b.CategoryId })
                .HasPrincipalKey(c => new { c.UserId, c.Id }).OnDelete(DeleteBehavior.Restrict);
            budget.HasIndex(b => new { b.UserId, b.Year, b.Month, b.CategoryId }).IsUnique();
            budget.ToTable(t => t.HasCheckConstraint("CK_Budget_Values",
                "[LimitAmount] BETWEEN 1 AND 10000000 AND [Month] BETWEEN 1 AND 12 AND [Year] BETWEEN 2020 AND 2100"));
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            // Identity creates users asynchronously. Save starter categories in the same transaction.
            foreach (var user in ChangeTracker.Entries<IdentityUser>().Where(e => e.State == EntityState.Added).ToList())
            {
                if (Categories.Local.Any(c => c.UserId == user.Entity.Id)) continue;
                foreach (var name in new[] { "Food & Dining", "Transportation", "Bills & Utilities", "School / Work", "Leisure", "Allowance / Salary" })
                    Categories.Add(new Category { UserId = user.Entity.Id, Name = name, Type = name == "Allowance / Salary" ? "Income" : "Expense" });
            }
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
    }
}
