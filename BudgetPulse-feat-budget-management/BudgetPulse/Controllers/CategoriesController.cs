using BudgetPulse.Services;
using BudgetPulse.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetPulse.Controllers;

[Authorize]
public sealed class CategoriesController(FinanceService finance) : Controller
{
    public async Task<IActionResult> Index() => View(await finance.ListCategoriesAsync());

    public async Task<IActionResult> Details(int id)
    {
        var row = await finance.FindCategoryAsync(id);
        return row is null ? NotFound() : View(row);
    }

    public IActionResult Create() => View("Form", new CategoryInput());

    public async Task<IActionResult> Edit(int id)
    {
        var row = await finance.FindCategoryAsync(id);
        if (row is null) return NotFound();
        var input = new CategoryInput
        {
            Name = row.Name,
            Type = row.Type,
        };
        return View("Form", input);
    }

    [HttpPost]
    public Task<IActionResult> Create(CategoryInput input) => Save(null, input);

    [HttpPost]
    public Task<IActionResult> Edit(int id, CategoryInput input) => Save(id, input);

    private async Task<IActionResult> Save(int? id, CategoryInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await finance.SaveCategoryAsync(id, input);
            if (result == SaveResult.Missing) return NotFound();
            if (result.Error is null)
            {
                TempData["Status"] = "Saved successfully.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        else if (id.HasValue && await finance.FindCategoryAsync(id.Value) is null) return NotFound();
        return View("Form", input);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var row = await finance.FindCategoryAsync(id);
        return row is null ? NotFound() : View(row);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> ConfirmDelete(int id)
    {
        var result = await finance.DeleteCategoryAsync(id);
        if (result == SaveResult.Missing) return NotFound();
        TempData["Status"] = result.Error ?? "Deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
