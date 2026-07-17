using Banking.Web.Models;
using Banking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Web.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly BankingApiClient _api;

    public ReportsController(BankingApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int days = 30)
    {
        ViewBag.Days = days;
        try
        {
            var stats = await _api.GetTransactionStatsAsync(days);
            return View(stats);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = $"Reports unavailable: {ex.Message} " +
                                "(Is the ClickHouse pipeline running? See docker/README notes.)";
            return View(new TransactionStatsDto([], []));
        }
    }
}
