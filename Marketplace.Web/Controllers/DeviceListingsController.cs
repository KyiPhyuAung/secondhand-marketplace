using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;

namespace Marketplace.Web.Controllers;

public class DeviceListingsController : Controller
{
    private readonly ApplicationDbContext _context;

    public DeviceListingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /DeviceListings/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /DeviceListings/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceListing listing)
    {
        Console.WriteLine("=================================");
        Console.WriteLine($"TITLE: {listing.Title}");
        Console.WriteLine($"CATEGORY: {listing.Category}");
        Console.WriteLine($"SPEC COUNT: {listing.Specifications.Count}");

        foreach (var spec in listing.Specifications)
        {
            Console.WriteLine($"SPEC: {spec.Name} = {spec.Value}");
        }

        Console.WriteLine("=================================");

        if (!ModelState.IsValid)
        {
            Console.WriteLine("MODEL STATE INVALID");

            foreach (var modelState in ModelState)
            {
                foreach (var error in modelState.Value.Errors)
                {
                    Console.WriteLine(
                        $"MODEL ERROR: {modelState.Key} - {error.ErrorMessage}"
                    );
                }
            }

            return View(listing);
        }

        listing.CreatedAt = DateTime.UtcNow;
        listing.Status = "Available";

        _context.DeviceListings.Add(listing);

        await _context.SaveChangesAsync();

        Console.WriteLine($"LISTING SAVED WITH ID: {listing.Id}");

        return RedirectToAction(
            nameof(Success),
            new { id = listing.Id }
        );
    }

    // GET: /DeviceListings
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var listings = await _context.DeviceListings
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(listings);
    }

    // GET: /DeviceListings/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var listing = await _context.DeviceListings
            .Include(x => x.Specifications)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (listing == null)
        {
            return NotFound();
        }

        return View(listing);
    }

    // GET: /DeviceListings/Success/5
    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var listing = await _context.DeviceListings
            .Include(x => x.Specifications)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (listing == null)
        {
            return NotFound();
        }

        return View(listing);
    }
}