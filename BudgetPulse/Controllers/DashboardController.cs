using BudgetPulse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetPulse.Controllers;

[Authorize]
public sealed class DashboardController(FinanceService finance) : Controller
{
    public async Task<IActionResult> Index(string? period)
    {
        var month = DateTime.Today;
        if (period != null && (!DateTime.TryParseExact(period + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out month) || month.Year is < 1 or > 9998)) return BadRequest();
        return View(await finance.SummaryAsync(month.Year, month.Month));
    }
}
