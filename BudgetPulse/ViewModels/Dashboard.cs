namespace BudgetPulse.ViewModels;

public sealed record Spending(string Name, decimal? Limit, decimal Spent)
{
    public decimal? Remaining => Limit - Spent;
}
public sealed record Dashboard(DateTime Month, decimal Income, List<Spending> Categories)
{
    public decimal Expenses => Categories.Sum(c => c.Spent);
    public decimal Net => Income - Expenses;
    public decimal Budget => Categories.Sum(c => c.Limit ?? 0m);
    public decimal BudgetedSpending => Categories.Where(c => c.Limit.HasValue).Sum(c => c.Spent);
    public decimal Remaining => Budget - BudgetedSpending;
    public decimal? Utilization => Budget == 0 ? null : BudgetedSpending / Budget;
}
