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


    // =========================
    // CREATE - GET
    // =========================

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }


    // =========================
    // CREATE - POST
    // =========================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DeviceListing listing,
        List<IFormFile> photos)
    {
        Console.WriteLine("=================================");
        Console.WriteLine($"TITLE: {listing.Title}");
        Console.WriteLine($"CATEGORY: {listing.Category}");
        Console.WriteLine($"SPEC COUNT: {listing.Specifications.Count}");
        Console.WriteLine($"PHOTO COUNT: {photos?.Count ?? 0}");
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


        // =========================
        // SAVE PHOTOS
        // =========================

        if (photos != null && photos.Count > 0)
        {
            var uploadFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "listings",
                listing.Id.ToString()
            );

            Directory.CreateDirectory(uploadFolder);

            for (int i = 0; i < photos.Count; i++)
            {
                var photo = photos[i];

                if (photo.Length == 0)
                {
                    continue;
                }

                var extension =
                    Path.GetExtension(photo.FileName);

                var fileName =
                    $"{Guid.NewGuid()}{extension}";

                var fullPath =
                    Path.Combine(
                        uploadFolder,
                        fileName
                    );

                using (
                    var stream =
                        new FileStream(
                            fullPath,
                            FileMode.Create
                        )
                )
                {
                    await photo.CopyToAsync(stream);
                }

                var listingPhoto =
                    new ListingPhoto
                    {
                        DeviceListingId = listing.Id,

                        FilePath =
                            $"/uploads/listings/{listing.Id}/{fileName}",

                        DisplayOrder = i,

                        IsPrimary = i == 0,

                        UploadedAt =
                            DateTime.UtcNow
                    };

                _context.ListingPhotos.Add(
                    listingPhoto
                );
            }

            await _context.SaveChangesAsync();
        }


        return RedirectToAction(
            nameof(Success),
            new { id = listing.Id }
        );
    }


    // =========================
    // INDEX / MARKETPLACE
    // =========================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? brand,
        string? category,
        string? sort)
    {
        var query =
            _context.DeviceListings
                .Include(x => x.Photos)
                .AsQueryable();


        // =========================
        // SEARCH
        // =========================

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            var pattern =
                $"%{search}%";

            query = query.Where(x =>

                EF.Functions.ILike(
                    x.Title,
                    pattern
                )

                ||

                EF.Functions.ILike(
                    x.Brand,
                    pattern
                )

                ||

                EF.Functions.ILike(
                    x.Model,
                    pattern
                )

                ||

                EF.Functions.ILike(
                    x.Category,
                    pattern
                )

                ||

                (
                    x.Description != null
                    &&
                    EF.Functions.ILike(
                        x.Description,
                        pattern
                    )
                )

                ||

                x.Specifications.Any(
                    spec =>
                        EF.Functions.ILike(
                            spec.Name,
                            pattern
                        )
                        ||
                        EF.Functions.ILike(
                            spec.Value,
                            pattern
                        )
                )

            );
        }


        // =========================
        // BRAND FILTER
        // =========================

        if (!string.IsNullOrWhiteSpace(brand))
        {
            query = query.Where(
                x => x.Brand == brand
            );
        }


        // =========================
        // CATEGORY FILTER
        // =========================

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(
                x => x.Category == category
            );
        }


        // =========================
        // SORT
        // =========================

        query = sort switch
        {
            "price-low" =>
                query.OrderBy(
                    x => x.ExpectedPrice
                ),

            "price-high" =>
                query.OrderByDescending(
                    x => x.ExpectedPrice
                ),

            "oldest" =>
                query.OrderBy(
                    x => x.CreatedAt
                ),

            _ =>
                query.OrderByDescending(
                    x => x.CreatedAt
                )
        };


        var listings =
            await query.ToListAsync();


        // =========================
        // AVAILABLE BRANDS
        // =========================

        var availableBrands =
            await _context.DeviceListings
                .Where(
                    x =>
                        x.Brand != null &&
                        x.Brand != ""
                )
                .Select(
                    x => x.Brand
                )
                .Distinct()
                .OrderBy(
                    x => x
                )
                .ToListAsync();


        ViewBag.Search = search;

        ViewBag.SelectedBrand = brand;

        ViewBag.SelectedCategory =
            category;

        ViewBag.SelectedSort =
            sort ?? "newest";

        ViewBag.AvailableBrands =
            availableBrands;


        return View(listings);
    }


    // =========================
    // LIVE SEARCH RESULTS
    // =========================

    [HttpGet]
    public async Task<IActionResult> SearchResults(
        string? search,
        string? brand,
        string? category,
        string? sort)
    {
        var query =
            _context.DeviceListings
                .Include(x => x.Photos)
                .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            var pattern = $"%{search}%";

            query = query.Where(x =>
                EF.Functions.ILike(x.Title, pattern)
                || EF.Functions.ILike(x.Brand, pattern)
                || EF.Functions.ILike(x.Model, pattern)
                || EF.Functions.ILike(x.Category, pattern)
                || (
                    x.Description != null
                    && EF.Functions.ILike(x.Description, pattern)
                )
                || x.Specifications.Any(spec =>
                    EF.Functions.ILike(spec.Name, pattern)
                    || EF.Functions.ILike(spec.Value, pattern)
                )
            );
        }

        if (!string.IsNullOrWhiteSpace(brand))
        {
            query = query.Where(x => x.Brand == brand);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(x => x.Category == category);
        }

        query = sort switch
        {
            "price-low" => query.OrderBy(x => x.ExpectedPrice),
            "price-high" => query.OrderByDescending(x => x.ExpectedPrice),
            "oldest" => query.OrderBy(x => x.CreatedAt),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };

        var listings = await query.ToListAsync();

        ViewBag.Search = search;
        ViewBag.SelectedBrand = brand;
        ViewBag.SelectedCategory = category;
        ViewBag.SelectedSort = sort ?? "newest";

        return PartialView("_ListingResults", listings);
    }


    // =========================
    // DETAILS
    // =========================

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var listing =
            await _context.DeviceListings

                .Include(
                    x => x.Specifications
                )

                .Include(
                    x => x.Photos
                )

                .FirstOrDefaultAsync(
                    x => x.Id == id
                );

        if (listing == null)
        {
            return NotFound();
        }

        return View(listing);
    }


    // =========================
    // SUCCESS
    // =========================

    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var listing =
            await _context.DeviceListings

                .Include(
                    x => x.Specifications
                )

                .Include(
                    x => x.Photos
                )

                .FirstOrDefaultAsync(
                    x => x.Id == id
                );

        if (listing == null)
        {
            return NotFound();
        }

        return View(listing);
    }
}