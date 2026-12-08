using BudgetPulse.Services;
using BudgetPulse.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetPulse.Controllers;

[Authorize]
public sealed class MonthlyBudgetsController(FinanceService finance) : Controller
{
    public async Task<IActionResult> Index() => View(await finance.ListMonthlyBudgetsAsync());

    public async Task<IActionResult> Details(int id)
    {
        var row = await finance.FindMonthlyBudgetAsync(id);
        return row is null ? NotFound() : View(row);
    }

    public async Task<IActionResult> Create() => await Form(new MonthlyBudgetInput());

    public async Task<IActionResult> Edit(int id)
    {
        var row = await finance.FindMonthlyBudgetAsync(id);
        if (row is null) return NotFound();
        var input = new MonthlyBudgetInput
        {
            CategoryId = row.CategoryId,
            LimitAmount = row.LimitAmount,
            Month = row.Month,
            Year = row.Year,
        };
        return await Form(input);
    }

    [HttpPost]
    public Task<IActionResult> Create(MonthlyBudgetInput input) => Save(null, input);

    [HttpPost]
    public Task<IActionResult> Edit(int id, MonthlyBudgetInput input) => Save(id, input);

    private async Task<IActionResult> Save(int? id, MonthlyBudgetInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await finance.SaveMonthlyBudgetAsync(id, input);
            if (result == SaveResult.Missing) return NotFound();
            if (result.Error is null)
            {
                TempData["Status"] = "Saved successfully.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        else if (id.HasValue && await finance.FindMonthlyBudgetAsync(id.Value) is null) return NotFound();
        return await Form(input);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var row = await finance.FindMonthlyBudgetAsync(id);
        return row is null ? NotFound() : View(row);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> ConfirmDelete(int id)
    {
        var result = await finance.DeleteMonthlyBudgetAsync(id);
        if (result == SaveResult.Missing) return NotFound();
        TempData["Status"] = result.Error ?? "Deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Form(MonthlyBudgetInput input)
    {
        input.Choices = await finance.ChoicesAsync(true);
        return View("Form", input);
    }
}
