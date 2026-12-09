using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Marketplace.Web.Models;
namespace Marketplace.Web.Controllers;
[Authorize, AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SettingsController(UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var u = await users.GetUserAsync(User);
        if (u == null) return Challenge();
        return View(new PrivacySettingsInput { ProfileAudience=u.ProfileAudience, DefaultListingAudience=u.DefaultListingAudience,
            HideFromPeople=u.HideFromPeople, DisableFriendRequests=u.DisableFriendRequests, ShareConnectEmail=u.ShareConnectEmail,
            MuteMessagePopups=u.MuteMessagePopups, MuteInterestPopups=u.MuteInterestPopups });
    }
    [HttpPost]
    public async Task<IActionResult> Index(PrivacySettingsInput input)
    {
        var u = await users.GetUserAsync(User);
        if (u == null) return Challenge();
        if (!ModelState.IsValid) return View(input);
        u.ProfileAudience=input.ProfileAudience; u.DefaultListingAudience=input.DefaultListingAudience;
        u.HideFromPeople=input.HideFromPeople; u.DisableFriendRequests=input.DisableFriendRequests;
        u.ShareConnectEmail=input.ShareConnectEmail; u.MuteMessagePopups=input.MuteMessagePopups; u.MuteInterestPopups=input.MuteInterestPopups;
        var result = await users.UpdateAsync(u);
        if (!result.Succeeded) { ModelState.AddModelError("", "Settings could not be saved. Reload and try again."); return View(input); }
        TempData["SettingsSaved"]="Your settings have been saved.";
        return RedirectToAction(nameof(Index));
    }
}
