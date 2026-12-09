using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;
namespace Marketplace.Web.ViewComponents;
public class WorkspaceViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> users) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var uid = users.GetUserId(HttpContext.User);
        ViewBag.SignedIn = uid != null;
        if (uid != null) {
            ViewBag.Posts = await db.DeviceListings.CountAsync(x => x.SellerId == uid);
            ViewBag.Available = await db.DeviceListings.CountAsync(x => x.SellerId == uid && x.Status == "Available");
            ViewBag.Received = await db.ListingInterests.CountAsync(x => db.DeviceListings.Any(d => d.Id == x.DeviceListingId && d.SellerId == uid));
            ViewBag.Saved = await db.ListingInterests.CountAsync(x => x.UserId == uid);
        }
        return View();
    }
}
