using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;

namespace Marketplace.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DeviceListingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DeviceListingsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }


    // Create listing: validate only editable fields, then publish the listing and
    // its uploaded photos together. Ordinary same-origin form POST works on LAN HTTP.
    private const long MaxListingPhoto = 10L * 1024 * 1024;
    private const long MaxListingPhotoTotal = 48L * 1024 * 1024;
    private const long MaxListingRequest = 56L * 1024 * 1024;
    private static readonly string[] ListingCategories = { "Smartphone", "MacBook", "Gaming Laptop",
        "Thin & Light Laptop", "Business Laptop", "Everyday Laptop" };
    private static readonly string[] ListingConditions = { "10/10", "9/10", "8/10", "7/10", "6/10", "5/10" };

    [Authorize, HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (user.IsSuspended || (user.SuspendedUntil.HasValue && user.SuspendedUntil.Value > DateTime.UtcNow)) return Forbid();
        return View(new CreateListingInput { Audience = user.DefaultListingAudience is >= 0 and <= 2 ? user.DefaultListingAudience : 0 });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxListingRequest)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxListingRequest, ValueCountLimit = 512)]
    public async Task<IActionResult> Create(CreateListingInput input, List<IFormFile>? photos)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (user.IsSuspended || (user.SuspendedUntil.HasValue && user.SuspendedUntil.Value > DateTime.UtcNow)) return Forbid();

        if (!string.IsNullOrWhiteSpace(input.Category) && !ListingCategories.Contains(input.Category))
            ModelState.AddModelError(nameof(input.Category), "Choose a supported device category.");
        if (!string.IsNullOrWhiteSpace(input.Condition) && !ListingConditions.Contains(input.Condition))
            ModelState.AddModelError(nameof(input.Condition), "Choose a supported condition.");
        if (input.ExpectedPrice.HasValue && decimal.Round(input.ExpectedPrice.Value, 2) != input.ExpectedPrice.Value)
            ModelState.AddModelError(nameof(input.ExpectedPrice), "Use at most two decimal places.");
        var specs = input.Specifications ?? new List<CreateListingSpecInput>();
        if (specs.Count > 32)
            ModelState.AddModelError(nameof(input.Specifications), "Use at most 32 specification fields.");
        if (specs.Any(x => !string.IsNullOrWhiteSpace(x.Value) && string.IsNullOrWhiteSpace(x.Name)))
            ModelState.AddModelError(nameof(input.Specifications), "A filled specification needs a name.");
        var files = (photos ?? new List<IFormFile>()).Where(f => f.Length != 0 || !string.IsNullOrEmpty(f.FileName)).ToList();
        if (files.Count > 8)
            ModelState.AddModelError("photos", "Choose up to 8 photos.");
        if (files.Any(f => f.Length <= 0 || f.Length > MaxListingPhoto) || files.Sum(f => f.Length) > MaxListingPhotoTotal)
            ModelState.AddModelError("photos", "Photos must be non-empty, at most 10 MiB each and 48 MiB combined.");
        var accepted = new List<(IFormFile File, string Extension)>();
        if (ModelState.IsValid)
        {
            foreach (var file in files)
            {
                string? extension;
                try { extension = await ListingPhotoExtension(file, HttpContext.RequestAborted); }
                catch (IOException)
                {
                    ModelState.AddModelError("photos", "A photo could not be read. Please select it again.");
                    break;
                }
                if (extension == null)
                {
                    ModelState.AddModelError("photos", "Use JPG, PNG or WebP images. Convert HEIC/HEIF or other formats before uploading.");
                    break;
                }
                accepted.Add((file, extension));
            }
        }
        if (!ModelState.IsValid) return View(input);

        var listing = new DeviceListing
        {
            Title = input.Title!.Trim(), Category = input.Category!, Brand = input.Brand!.Trim(),
            Model = input.Model!.Trim(), Condition = input.Condition!, ExpectedPrice = input.ExpectedPrice!.Value,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            Audience = input.Audience, CreatedAt = DateTime.UtcNow, SellerId = user.Id, Status = "Available",
            Specifications = specs.Where(x => !string.IsNullOrWhiteSpace(x.Value))
                .Select(x => new ListingSpecification { Name = x.Name!.Trim(), Value = x.Value!.Trim() }).ToList()
        };
        var logger = HttpContext.RequestServices.GetRequiredService<ILogger<DeviceListingsController>>();
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var written = new List<string>();
        bool commitAttempted = false;
        try
        {
            await using var tx = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            _context.DeviceListings.Add(listing);
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            if (accepted.Count > 0)
            {
                var folder = Path.Combine(env.WebRootPath, "uploads", "listings", listing.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Directory.CreateDirectory(folder);
                for (int i = 0; i < accepted.Count; i++)
                {
                    var file = accepted[i];
                    var name = Guid.NewGuid().ToString("N") + file.Extension;
                    var path = Path.Combine(folder, name);
                    await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
                    {
                        written.Add(path);
                        await file.File.CopyToAsync(target, HttpContext.RequestAborted);
                    }
                    _context.ListingPhotos.Add(new ListingPhoto
                    {
                        DeviceListingId = listing.Id, FilePath = $"/uploads/listings/{listing.Id}/{name}",
                        DisplayOrder = i, IsPrimary = i == 0, UploadedAt = DateTime.UtcNow
                    });
                }
                await _context.SaveChangesAsync(HttpContext.RequestAborted);
            }
            commitAttempted = true;
            await tx.CommitAsync(HttpContext.RequestAborted);
        }
        catch (Exception ex)
        {
            // If commit was attempted, its outcome may be unknown. Keep files rather
            // than accidentally deleting photos of an already committed listing.
            if (!commitAttempted)
                foreach (var path in written)
                    try { System.IO.File.Delete(path); } catch (Exception cleanup) { logger.LogWarning(cleanup, "Listing upload cleanup failed."); }
            logger.LogError(ex, "Listing publish failed. TraceId {TraceId}", HttpContext.TraceIdentifier);
            if (ex is OperationCanceledException && HttpContext.RequestAborted.IsCancellationRequested) throw;
            ModelState.AddModelError("", commitAttempted
                ? "The server could not confirm the save. Check My Listings before trying again."
                : "The listing could not be saved. Check your photos or try again. If this continues, tell the host the reference below.");
            ViewBag.PublishReference = HttpContext.TraceIdentifier;
            return View(input);
        }
        return RedirectToAction(nameof(Success), new { id = listing.Id });
    }

    // Determine extension from content, not the browser-supplied filename/MIME type.
    private static async Task<string?> ListingPhotoExtension(IFormFile file, CancellationToken ct)
    {
        if (file.Length < 12) return null;
        await using var stream = file.OpenReadStream();
        var head = new byte[12];
        await stream.ReadExactlyAsync(head, ct);
        if (head[0] == 255 && head[1] == 216 && head[2] == 255) return ".jpg";
        if (head.AsSpan(0, 8).SequenceEqual(new byte[] {137, 80, 78, 71, 13, 10, 26, 10})) return ".png";
        if (head.AsSpan(0, 4).SequenceEqual("RIFF"u8) && head.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }

    // =========================
    // MY LISTINGS
    // =========================

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> MyListings()
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var listings = await _context.DeviceListings
            .Include(x => x.Photos)
            .Where(x => x.SellerId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        ViewBag.InterestCounts = await _context.ListingInterests
            .Where(x => _context.DeviceListings.Any(d => d.Id == x.DeviceListingId && d.SellerId == userId))
            .GroupBy(x => x.DeviceListingId).Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count);
        return View(listings);
    }


    // =========================
    // INDEX / MARKETPLACE
    // =========================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? brand,
        string? category,
        string? sort,
        decimal? minPrice,
        decimal? maxPrice)
    {
        var query =
            _context.VisibleListings(_userManager.GetUserId(User))
                .Where(x => x.Status == "Available")
                .Include(x => x.Photos)
                .Include(x => x.Seller)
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

        if (minPrice.HasValue)
        {
            query = query.Where(x => x.ExpectedPrice >= minPrice.Value);
        }
        if (maxPrice.HasValue)
        {
            query = query.Where(x => x.ExpectedPrice <= maxPrice.Value);
        }
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;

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
            await _context.VisibleListings(_userManager.GetUserId(User))
                .Where(
                    x =>
                        x.Status == "Available" && x.Brand != null &&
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
        ViewBag.PriceCeiling = Math.Max(20000000m, Math.Ceiling((await _context.VisibleListings(_userManager.GetUserId(User)).AsNoTracking().Where(x => x.Status == "Available").MaxAsync(x => (decimal?)x.ExpectedPrice) ?? 0m) / 1000000m) * 1000000m);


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
        string? sort,
        decimal? minPrice,
        decimal? maxPrice)
    {
        var query =
            _context.VisibleListings(_userManager.GetUserId(User))
                .Where(x => x.Status == "Available")
                .Include(x => x.Photos)
                .Include(x => x.Seller)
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

        if (minPrice.HasValue)
        {
            query = query.Where(x => x.ExpectedPrice >= minPrice.Value);
        }
        if (maxPrice.HasValue)
        {
            query = query.Where(x => x.ExpectedPrice <= maxPrice.Value);
        }
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;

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
            await _context.VisibleListings(_userManager.GetUserId(User))

                .Include(
                    x => x.Specifications
                )

                .Include(
                    x => x.Photos
                )

                .Include(x => x.Seller)
                .FirstOrDefaultAsync(
                    x => x.Id == id
                );

        if (listing == null)
        {
            return NotFound();
        }

        ViewBag.PriceCeiling = Math.Max(20000000m, Math.Ceiling((await _context.VisibleListings(_userManager.GetUserId(User)).AsNoTracking().MaxAsync(x => (decimal?)x.ExpectedPrice) ?? 0m) / 1000000m) * 1000000m);
        var viewerId = _userManager.GetUserId(User);
        ViewBag.IsOwner = viewerId != null && listing.SellerId == viewerId;
        ViewBag.Interested = viewerId != null && await _context.ListingInterests.AnyAsync(x => x.DeviceListingId == id && x.UserId == viewerId);
        ViewBag.InterestCount = await _context.ListingInterests.CountAsync(x => x.DeviceListingId == id);
        ViewBag.SellerPostCount = listing.SellerId == null ? 0 : await _context.VisibleListings(viewerId).CountAsync(x => x.SellerId == listing.SellerId);
        ViewBag.RelatedListings = await _context.VisibleListings(viewerId).AsNoTracking()
            .Include(x => x.Photos)
            .Where(x => x.Id != listing.Id && x.Category == listing.Category && x.Status == "Available")
            .OrderByDescending(x => x.CreatedAt)
            .Take(4)
            .ToListAsync();

        return View(listing);
    }


    // =========================
    // SUCCESS
    // =========================

    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var listing =
            await _context.VisibleListings(_userManager.GetUserId(User))

                .Include(
                    x => x.Specifications
                )

                .Include(
                    x => x.Photos
                )

                .Include(x => x.Seller)
                .FirstOrDefaultAsync(
                    x => x.Id == id
                );

        if (listing == null)
        {
            return NotFound();
        }

        return View(listing);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetInterest(int id, bool interested, bool welcome = false)
    {
        var uid = _userManager.GetUserId(User);
        if (uid == null) return Challenge();
        if (!interested && !await _context.VisibleListings(uid).AnyAsync(d => d.Id == id)) {
            await _context.ListingInterests.Where(i => i.DeviceListingId == id && i.UserId == uid).ExecuteDeleteAsync();
            return RedirectToAction(nameof(InterestedListings));
        }
        if (!await _context.VisibleListings(uid).AnyAsync(d => d.Id == id)) return NotFound();
        await using var tx = await _context.Database.BeginTransactionAsync();
        // Coordinate with sale-status changes and Start: no new interest or welcome after sale.
        if (interested) await _context.DeviceListings.FromSqlInterpolated($"SELECT * FROM \"DeviceListings\" WHERE \"Id\" = {id} FOR UPDATE").AsNoTracking().ToListAsync();
        var listing = await _context.VisibleListings(uid).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (listing == null) return NotFound();
        if (listing.SellerId == uid) return Forbid();
        if (interested && listing.SellerId != null && await _context.IsBlocked(uid,listing.SellerId)) return Forbid();
        if (interested && listing.Status != "Available") return BadRequest("Listing is not available.");
        var welcomeCreated = false;
        if (interested)
        {
            if (welcome && !string.IsNullOrWhiteSpace(listing.SellerId))
            {
                // Only the first save can create a welcome conversation. The welcome is explicitly platform-generated.
                var now = DateTime.UtcNow;
                const string greeting = "စိတ်ဝင်စားပေးတဲ့အတွက် ကျေးဇူးတင်ပါတယ်။ ဝယ်ယူလိုပါက စက်အခြေအနေ၊ ဈေးနှုန်း၊ Warranty နှင့် သိလိုသောအချက်များကို seller ထံ မေးမြန်းနိုင်ပါတယ်။\nThanks for your interest! Ask the seller about condition, price, warranty or any other details.";
                var greeted = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    WITH saved AS (
                        INSERT INTO "ListingInterests" ("DeviceListingId", "UserId", "CreatedAt")
                        VALUES ({id}, {uid}, {now}) ON CONFLICT ("DeviceListingId", "UserId") DO NOTHING
                        RETURNING "DeviceListingId"
                    ), opened AS (
                        INSERT INTO "ConnectConversations" ("DeviceListingId", "BuyerId", "SellerId", "UpdatedAt", "Revision", "BuyerClearedThrough", "SellerClearedThrough", "BuyerHidden", "SellerHidden", "BuyerMuted", "SellerMuted")
                        SELECT d."Id", {uid}, d."SellerId", {now}, 0, 0, 0, FALSE, FALSE, FALSE, FALSE
                        FROM saved s JOIN "DeviceListings" d ON d."Id" = s."DeviceListingId"
                        JOIN "AspNetUsers" seller ON seller."Id" = d."SellerId"
                        JOIN "AspNetUsers" buyer ON buyer."Id" = {uid}
                        WHERE d."Status" = 'Available' AND d."SellerId" <> {uid}
                          AND NOT EXISTS (SELECT 1 FROM "NexoraBlocks" b WHERE (b."BlockerId"={uid} AND b."BlockedId"=seller."Id") OR (b."BlockedId"={uid} AND b."BlockerId"=seller."Id"))
                          AND NOT seller."IsSuspended" AND (seller."SuspendedUntil" IS NULL OR seller."SuspendedUntil" <= {now})
                          AND NOT buyer."IsSuspended" AND (buyer."SuspendedUntil" IS NULL OR buyer."SuspendedUntil" <= {now})
                        ON CONFLICT ("DeviceListingId", "BuyerId") DO NOTHING
                        RETURNING "Id", "SellerId"
                    )
                    INSERT INTO "ConnectMessages" ("ConversationId", "SenderId", "Kind", "Body", "CreatedAt")
                    SELECT "Id", "SellerId", 'Welcome', {greeting}, {now} FROM opened
                    """);
                if (greeted > 0) TempData["ConnectWelcomeR98"] = "Device saved. Your Nexora welcome is ready in Messages.";
                welcomeCreated = greeted > 0;
            }
            else
            {
            await _context.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"ListingInterests\" (\"DeviceListingId\", \"UserId\", \"CreatedAt\") VALUES ({id}, {uid}, {DateTime.UtcNow}) ON CONFLICT (\"DeviceListingId\", \"UserId\") DO NOTHING");
            }
        }
        else
        {
            await _context.ListingInterests.Where(x => x.DeviceListingId == id && x.UserId == uid).ExecuteDeleteAsync();
        }
        await tx.CommitAsync();
        // Notify after the transaction commits; a newly greeted buyer also refreshes.
        if (!string.IsNullOrWhiteSpace(listing.SellerId))
        {
            var pulse = HttpContext.RequestServices.GetService<IHubContext<Marketplace.Web.Hubs.ConnectHub>>();
            if (pulse != null)
            {
                try { await pulse.Clients.Users(welcomeCreated ? new[] { uid, listing.SellerId! } : new[] { listing.SellerId! }).SendAsync("ConnectChanged"); }
                catch (Exception) { /* Current interest data is persisted; polling will recover. */ }
            }
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var uid = _userManager.GetUserId(User);
        if (uid == null) return Challenge();
        var item = await _context.DeviceListings.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        if (item.SellerId != uid) return Forbid();
        ViewBag.ListingId = id;
        ViewBag.ListingStatus = item.Status;
        return View(new EditListingInput { Title = item.Title, Brand = item.Brand, Model = item.Model, Condition = item.Condition, ExpectedPrice = item.ExpectedPrice, Description = item.Description, Audience = item.Audience });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditListingInput input)
    {
        var uid = _userManager.GetUserId(User);
        if (uid == null) return Challenge();
        var item = await _context.DeviceListings.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();
        if (item.SellerId != uid) return Forbid();
        ViewBag.ListingId = id;
        ViewBag.ListingStatus = item.Status;
        if (!ModelState.IsValid) return View(input);
        item.Title = input.Title.Trim(); item.Brand = input.Brand.Trim(); item.Model = input.Model.Trim();
        item.Condition = input.Condition.Trim(); item.ExpectedPrice = input.ExpectedPrice; item.Description = input.Description; item.Audience = input.Audience;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    // Single status mutation for My Listings, Edit and the seller's deal room.
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvailability(int id, string status, string expectedStatus, string source = "listings", long? conversationId = null)
    {
        var uid = _userManager.GetUserId(User);
        if (uid == null) return Challenge();
        if (source is not ("listings" or "edit" or "chat") ||
            status is not ("Available" or "Sold") || expectedStatus is not ("Available" or "Sold"))
            return BadRequest("Invalid listing status.");
        var now = DateTime.UtcNow;
        if (!await _context.Users.AnyAsync(u => u.Id == uid && !u.IsSuspended &&
            (u.SuspendedUntil == null || u.SuspendedUntil <= now))) return Forbid();
        // Authorize before acquiring a row lock; recheck after acquiring it.
        if (!await _context.DeviceListings.AsNoTracking().AnyAsync(d => d.Id == id && d.SellerId == uid))
            return NotFound();
        if (source == "chat" && (!conversationId.HasValue || !await _context.ConnectConversations.AsNoTracking()
            .AnyAsync(c => c.Id == conversationId.Value && c.DeviceListingId == id && c.SellerId == uid)))
            return Forbid();

        await using var tx = await _context.Database.BeginTransactionAsync();
        var locked = await _context.DeviceListings
            .FromSqlInterpolated($"SELECT * FROM \"DeviceListings\" WHERE \"Id\" = {id} FOR UPDATE")
            .ToListAsync();
        var item = locked.SingleOrDefault();
        if (item == null || item.SellerId != uid) return NotFound();
        if (item.Status != expectedStatus) {
            if (source == "chat") return Conflict("Listing status changed. Refresh and try again.");
            TempData["ListingAvailabilityNotice"] = "Listing status changed on another device. Review the current status.";
            return source == "edit" ? RedirectToAction(nameof(Edit), new { id }) : RedirectToAction(nameof(MyListings));
        }
        if (item.Status != status) {
            item.Status = status;
            // Preserve offer history, but do not let reopening revive expired offers.
            if (status == "Sold") {
                await _context.ConnectMessages.Where(m => m.Conversation.DeviceListingId == id &&
                    m.Kind == "Offer" && m.OfferState == "Pending")
                    .ExecuteUpdateAsync(set => set.SetProperty(m => m.OfferState, "Closed"));
            }
            await _context.SaveChangesAsync();
        }
        await tx.CommitAsync();
        // All affected conversations refresh, not just the current buyer.
        var buyers = await _context.ConnectConversations.AsNoTracking()
            .Where(c => c.DeviceListingId == id).Select(c => c.BuyerId).Distinct().ToListAsync();
        buyers.Add(uid);
        var hub = HttpContext.RequestServices.GetService<IHubContext<Marketplace.Web.Hubs.ConnectHub>>();
        if (hub != null) {
            try { await hub.Clients.Users(buyers.Distinct().ToList()).SendAsync("ConnectChanged"); }
            catch (Exception) { /* Polling will read the committed status. */ }
        }
        if (source == "chat") return Ok(new { status });
        TempData["ListingAvailabilityNotice"] = status == "Sold" ? "Marked sold out. Pending offers closed." : "Listing is available again.";
        return source == "edit" ? RedirectToAction(nameof(Edit), new { id }) : RedirectToAction(nameof(MyListings));
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> InterestedListings()
    {
        var uid = _userManager.GetUserId(User);
        if (uid == null) return Challenge();
        var items = await _context.VisibleListings(uid).AsNoTracking().Include(x => x.Photos)
            .Where(x => _context.ListingInterests.Any(i => i.DeviceListingId == x.Id && i.UserId == uid))
            .OrderByDescending(x => x.CreatedAt).ToListAsync();
        return View(items);
    }
}
