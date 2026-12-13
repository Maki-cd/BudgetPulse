using System.Security.Claims;
using BudgetPulse.Data;
using BudgetPulse.Models;
using BudgetPulse.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BudgetPulse.Services;

public sealed class FinanceService(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    private string Owner => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("An authenticated account is required.");

    public async Task<List<SelectListItem>> ChoicesAsync(bool expenseOnly) =>
        await Categories.Where(c => !expenseOnly || c.Type == "Expense").OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();

    private IQueryable<Category> Categories => db.Categories.Where(x => x.UserId == Owner);

    public Task<List<Category>> ListCategoriesAsync() =>
        Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();

    public Task<Category?> FindCategoryAsync(int id) =>
        Categories.SingleOrDefaultAsync(x => x.Id == id);

    public async Task<SaveResult> SaveCategoryAsync(int? id, CategoryInput input)
    {
        await using var scope = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var row = id.HasValue ? await FindCategoryAsync(id.Value) : new Category { UserId = Owner };
        if (row is null) return SaveResult.Missing;
        if (await Categories.AnyAsync(c => c.Id != row.Id && c.Name == input.Name.Trim()))
            return new("A category with this name already exists.");
        if (row.Id != 0 && row.Type != input.Type &&
            (await Transactions.AnyAsync(t => t.CategoryId == row.Id) || await MonthlyBudgets.AnyAsync(b => b.CategoryId == row.Id)))
            return new("A category in use must keep its original type.");
        row.Name = input.Name.Trim();
        row.Type = input.Type.Trim();
        if (!id.HasValue) db.Add(row);
        await db.SaveChangesAsync();
        await scope.CommitAsync();
        return SaveResult.Success;
    }

    public async Task<SaveResult> DeleteCategoryAsync(int id)
    {
        var row = await FindCategoryAsync(id);
        if (row is null) return SaveResult.Missing;
        if (await Transactions.AnyAsync(t => t.CategoryId == id) || await MonthlyBudgets.AnyAsync(b => b.CategoryId == id))
            return new("This category is in use. Reassign its transactions and budgets before deleting it.");
        db.Remove(row);
        await db.SaveChangesAsync();
        return SaveResult.Success;
    }

    private IQueryable<MonthlyBudget> MonthlyBudgets => db.MonthlyBudgets.Where(x => x.UserId == Owner);

    public Task<List<MonthlyBudget>> ListMonthlyBudgetsAsync() =>
        MonthlyBudgets.AsNoTracking().Include(x => x.Category).OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).ThenBy(x => x.Category!.Name).ToListAsync();

    public Task<MonthlyBudget?> FindMonthlyBudgetAsync(int id) =>
        MonthlyBudgets.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == id);

    public async Task<SaveResult> SaveMonthlyBudgetAsync(int? id, MonthlyBudgetInput input)
    {
        await using var scope = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var row = id.HasValue ? await FindMonthlyBudgetAsync(id.Value) : new MonthlyBudget { UserId = Owner };
        if (row is null) return SaveResult.Missing;
        if (!await Categories.AnyAsync(c => c.Id == input.CategoryId && c.Type == "Expense"))
            return new("Select an available expense category.");
        if (await MonthlyBudgets.AnyAsync(b => b.Id != row.Id && b.CategoryId == input.CategoryId && b.Month == input.Month && b.Year == input.Year))
            return new("This category already has a budget for the selected month.");
        row.CategoryId = input.CategoryId;
        row.LimitAmount = input.LimitAmount;
        row.Month = input.Month;
        row.Year = input.Year;
        if (!id.HasValue) db.Add(row);
        await db.SaveChangesAsync();
        await scope.CommitAsync();
        return SaveResult.Success;
    }

    public async Task<SaveResult> DeleteMonthlyBudgetAsync(int id)
    {
        var row = await FindMonthlyBudgetAsync(id);
        if (row is null) return SaveResult.Missing;
        db.Remove(row);
        await db.SaveChangesAsync();
        return SaveResult.Success;
    }

    private IQueryable<Transaction> Transactions => db.Transactions.Where(x => x.UserId == Owner);

    public Task<List<Transaction>> ListTransactionsAsync() =>
        Transactions.AsNoTracking().Include(x => x.Category).OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync();

    public Task<Transaction?> FindTransactionAsync(int id) =>
        Transactions.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == id);

    public async Task<SaveResult> SaveTransactionAsync(int? id, TransactionInput input)
    {
        await using var scope = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var row = id.HasValue ? await FindTransactionAsync(id.Value) : new Transaction { UserId = Owner };
        if (row is null) return SaveResult.Missing;
        if (!await Categories.AnyAsync(c => c.Id == input.CategoryId))
            return new("Select an available category.");
        row.CategoryId = input.CategoryId;
        row.Amount = input.Amount;
        row.Date = input.Date.Date;
        row.PaymentMethod = input.PaymentMethod.Trim();
        row.Notes = input.Notes;
        if (!id.HasValue) db.Add(row);
        await db.SaveChangesAsync();
        await scope.CommitAsync();
        return SaveResult.Success;
    }

    public async Task<SaveResult> DeleteTransactionAsync(int id)
    {
        var row = await FindTransactionAsync(id);
        if (row is null) return SaveResult.Missing;
        db.Remove(row);
        await db.SaveChangesAsync();
        return SaveResult.Success;
    }

    public async Task<Dashboard> SummaryAsync(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var totals = await Transactions.Where(t => t.Date >= start && t.Date < end)
            .GroupBy(t => new { t.CategoryId, t.Category!.Name, t.Category.Type })
            .Select(g => new { g.Key.CategoryId, g.Key.Name, g.Key.Type, Amount = g.Sum(t => t.Amount) }).ToListAsync();
        var budgets = await MonthlyBudgets.Where(b => b.Year == year && b.Month == month)
            .Select(b => new { b.CategoryId, b.Category!.Name, b.LimitAmount }).ToListAsync();
        var expenses = totals.Where(t => t.Type == "Expense").ToDictionary(t => t.CategoryId);
        var rows = budgets.Select(b => new Spending(b.Name, b.LimitAmount, expenses.GetValueOrDefault(b.CategoryId)?.Amount ?? 0m))
            .Concat(expenses.Values.Where(t => budgets.All(b => b.CategoryId != t.CategoryId)).Select(t => new Spending(t.Name, null, t.Amount)))
            .OrderBy(r => r.Name).ToList();
        return new(start, totals.Where(t => t.Type == "Income").Sum(t => t.Amount), rows);
    }
}

public sealed record SaveResult(string? Error, bool NotFound = false)
{
    public static readonly SaveResult Missing = new(null, true);
    public static readonly SaveResult Success = new(Error: null);
}
