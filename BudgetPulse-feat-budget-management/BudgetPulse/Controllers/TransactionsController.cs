using BudgetPulse.Services;
using BudgetPulse.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetPulse.Controllers;

[Authorize]
public sealed class TransactionsController(FinanceService finance) : Controller
{
    public async Task<IActionResult> Index() => View(await finance.ListTransactionsAsync());

    public async Task<IActionResult> Details(int id)
    {
        var row = await finance.FindTransactionAsync(id);
        return row is null ? NotFound() : View(row);
    }

    public async Task<IActionResult> Create() => await Form(new TransactionInput());

    public async Task<IActionResult> Edit(int id)
    {
        var row = await finance.FindTransactionAsync(id);
        if (row is null) return NotFound();
        var input = new TransactionInput
        {
            CategoryId = row.CategoryId,
            Amount = row.Amount,
            Date = row.Date,
            PaymentMethod = row.PaymentMethod,
            Notes = row.Notes,
        };
        return await Form(input);
    }

    [HttpPost]
    public Task<IActionResult> Create(TransactionInput input) => Save(null, input);

    [HttpPost]
    public Task<IActionResult> Edit(int id, TransactionInput input) => Save(id, input);

    private async Task<IActionResult> Save(int? id, TransactionInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await finance.SaveTransactionAsync(id, input);
            if (result == SaveResult.Missing) return NotFound();
            if (result.Error is null)
            {
                TempData["Status"] = "Saved successfully.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        else if (id.HasValue && await finance.FindTransactionAsync(id.Value) is null) return NotFound();
        return await Form(input);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var row = await finance.FindTransactionAsync(id);
        return row is null ? NotFound() : View(row);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> ConfirmDelete(int id)
    {
        var result = await finance.DeleteTransactionAsync(id);
        if (result == SaveResult.Missing) return NotFound();
        TempData["Status"] = result.Error ?? "Deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Form(TransactionInput input)
    {
        input.Choices = await finance.ChoicesAsync(false);
        return View("Form", input);
    }
}
