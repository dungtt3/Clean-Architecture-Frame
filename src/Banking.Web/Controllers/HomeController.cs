using System.Diagnostics;
using Banking.Web.Models;
using Banking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Web.Controllers;

public class HomeController : Controller
{
    private readonly BankingApiClient _api;

    public HomeController(BankingApiClient api)
    {
        _api = api;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        try
        {
            var accounts = await _api.GetAccountsAsync();
            return View(accounts);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return View(new List<AccountDto>());
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
