using System.Diagnostics;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Marketplace.Web.Models;

namespace Marketplace.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var visible = _context.VisibleListings(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var latest = await visible.AsNoTracking()
            .Include(x => x.Photos)
            .Include(x => x.Seller)
            .Where(x => x.Status == "Available")
            .OrderByDescending(x => x.CreatedAt)
            .Take(6)
            .ToListAsync();
        ViewBag.PriceCeiling = Math.Max(20000000m, Math.Ceiling((await visible.AsNoTracking().MaxAsync(x => (decimal?)x.ExpectedPrice) ?? 0m) / 1000000m) * 1000000m);
        return View(latest);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
