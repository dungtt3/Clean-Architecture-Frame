using Banking.Web.Models;
using Banking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Web.Controllers;

[Authorize]
public class AccountsController : Controller
{
    private readonly BankingApiClient _api;

    public AccountsController(BankingApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, int page = 1)
    {
        try
        {
            var account = await _api.GetAccountAsync(id);
            var transactions = await _api.GetTransactionsAsync(id, page);
            return View(new AccountDetailsViewModel { Account = account, Transactions = transactions, Page = page });
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Home");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(OpenAccountViewModel model)
    {
        try
        {
            var account = await _api.OpenAccountAsync(model.Currency);
            TempData["Success"] = $"Account {account.AccountNumber} opened.";
            return RedirectToAction("Details", new { id = account.Id });
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Index", "Home");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deposit(AmountViewModel model)
    {
        try
        {
            await _api.DepositAsync(model.AccountId, model.Amount, model.Description);
            TempData["Success"] = $"Deposited {model.Amount:0.00}.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction("Details", new { id = model.AccountId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(AmountViewModel model)
    {
        try
        {
            await _api.WithdrawAsync(model.AccountId, model.Amount, model.Description);
            TempData["Success"] = $"Withdrew {model.Amount:0.00}.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction("Details", new { id = model.AccountId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(TransferViewModel model)
    {
        try
        {
            var result = await _api.TransferAsync(
                model.FromAccountId, model.ToAccountNumber, model.Amount, model.Description);
            TempData["Success"] = $"Transferred {result.Amount:0.00} to {result.ToAccountNumber}.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction("Details", new { id = model.FromAccountId });
    }
}
