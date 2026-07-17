using Banking.Web.Models;
using Banking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly BankingApiClient _api;

    public ProfileController(BankingApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var profile = await _api.GetProfileAsync();
            var model = profile is null
                ? new ProfileViewModel { FullName = User.Identity?.Name ?? string.Empty }
                : new ProfileViewModel
                {
                    FullName = profile.FullName,
                    PhoneNumber = profile.PhoneNumber,
                    Street = profile.Street,
                    City = profile.City,
                    Country = profile.Country
                };
            return View(model);
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return View(new ProfileViewModel());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _api.SaveProfileAsync(model);
            TempData["Success"] = "Profile saved to MongoDB.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction("Index");
    }
}
