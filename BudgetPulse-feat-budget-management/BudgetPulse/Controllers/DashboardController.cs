using BudgetPulse.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace BudgetPulse.Controllers;

[Authorize]
public sealed class DashboardController(FinanceService finance) : Controller
{
    public async Task<IActionResult> Index(string? period)
    {
        var month = DateTime.Today;

        if (!string.IsNullOrWhiteSpace(period))
        {
            if (!DateTime.TryParseExact(
                    period + "-01",
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out month) || month.Year is < 2000 or > 2100)
            {
                month = DateTime.Today;
                TempData["WarningMessage"] = $"Invalid period '{period}'. Showing {month:MMMM yyyy} instead.";
            }
        }

        return View(await finance.SummaryAsync(month.Year, month.Month));
    }
}