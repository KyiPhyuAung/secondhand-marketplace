using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Hubs;
using Marketplace.Web.Models;
using Npgsql;

namespace Marketplace.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ConnectController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    IHubContext<ConnectHub> hub, ILogger<ConnectController> logger) : Controller
{
    private string Uid => users.GetUserId(User)!;
    private IQueryable<ConnectConversation> Mine() => db.ConnectConversations.Where(c => c.BuyerId == Uid || c.SellerId == Uid);
    private async Task<bool> CanWrite() => await db.Users.AnyAsync(u => u.Id == Uid && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= DateTime.UtcNow));
    private static string Label(ApplicationUser u, string fallback) => string.IsNullOrWhiteSpace(u.DisplayName) ? fallback + " (name not set)" : u.DisplayName;
    private const int MaxPhoto = 5 * 1024 * 1024;
    private async Task Notify(ConnectConversation c)
    {
        try { await hub.Clients.Users(new[] { c.BuyerId, c.SellerId }).SendAsync("ConnectChanged", c.Id); }
        catch (Exception ex) { logger.LogWarning(ex, "Connect notification failed; polling will refresh the inbox."); }
    }
    [HttpGet]
    public IActionResult Index(long? id, bool offer = false)
    {
        ViewBag.ConversationId = id;
        ViewBag.OpenOffer = offer;
        return View();
    }
    [HttpPost]
    public async Task<IActionResult> Start(int listingId, bool offer = false)
    {
        if (!await CanWrite()) return Forbid();
        if (!await db.VisibleListings(Uid).AnyAsync(x => x.Id == listingId)) return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.DeviceListings.FromSqlInterpolated($"SELECT * FROM \"DeviceListings\" WHERE \"Id\" = {listingId} FOR UPDATE").AsNoTracking().ToListAsync();
        var listing = await db.VisibleListings(Uid).AsNoTracking().FirstOrDefaultAsync(x => x.Id == listingId);
        if (listing == null) return NotFound();
        if (listing.SellerId == Uid || string.IsNullOrWhiteSpace(listing.SellerId)) return BadRequest("This listing cannot be messaged by this account.");
        if (await db.IsBlocked(Uid,listing.SellerId)) return Forbid();
        var existing = await Mine().AsNoTracking().FirstOrDefaultAsync(c => c.DeviceListingId == listingId && c.BuyerId == Uid);
        if (existing != null) { await Reopen(existing.Id); await tx.CommitAsync(); return RedirectToAction(nameof(Index), new { id = existing.Id, offer }); }
        if (listing.Status != "Available") return BadRequest("Listing is not available.");
        var c = new ConnectConversation { DeviceListingId = listingId, BuyerId = Uid, SellerId = listing.SellerId };
        db.ConnectConversations.Add(c);
        var greet = await db.Users.AnyAsync(u => u.Id == listing.SellerId && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= DateTime.UtcNow));
        ConnectMessage? welcome = null;
        if (greet) {
            welcome = new ConnectMessage { Conversation = c, SenderId = listing.SellerId, Kind = "Welcome", Body = "စိတ်ဝင်စားပေးတဲ့အတွက် ကျေးဇူးတင်ပါတယ်။ ဝယ်ယူလိုပါက စက်အခြေအနေ၊ ဈေးနှုန်း၊ Warranty နှင့် သိလိုသောအချက်များကို seller ထံ မေးမြန်းနိုင်ပါတယ်။\nThanks for your interest! Ask the seller about condition, price, warranty or any other details." };
            db.ConnectMessages.Add(welcome);
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (welcome != null) db.Entry(welcome).State = EntityState.Detached;
            db.Entry(c).State = EntityState.Detached;
            existing = await Mine().AsNoTracking().FirstOrDefaultAsync(x => x.DeviceListingId == listingId && x.BuyerId == Uid);
            if (existing == null) throw;
            await tx.CommitAsync();
            return RedirectToAction(nameof(Index), new { id = existing.Id, offer });
        }
        await tx.CommitAsync();
        await Notify(c);
        return RedirectToAction(nameof(Index), new { id = c.Id, offer });
    }
    private async Task<bool> CanSendTo(ConnectConversation c)
    {
        var counterpart = c.BuyerId == Uid ? c.SellerId : c.BuyerId;
        if (await db.IsBlocked(Uid,counterpart)) return false;
        if (c.DeviceListingId != null) return true;
        var now = DateTime.UtcNow;
        var peer = c.BuyerId == Uid ? c.SellerId : c.BuyerId;
        var (a,b) = NexoraFriendship.Pair(Uid, peer);
        return await db.NexoraFriendships.AnyAsync(f => f.UserAId == a && f.UserBId == b && f.Accepted)
            && await db.Users.AnyAsync(u => u.Id == peer && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= now));
    }
    [HttpPost]
    public async Task<IActionResult> StartDirect(string id)
    {
        if (!await CanWrite()) return Forbid();
        if (string.IsNullOrWhiteSpace(id) || id == Uid) return BadRequest();
        var (a,b) = NexoraFriendship.Pair(Uid,id);
        var c = new ConnectConversation { BuyerId = a, SellerId = b };
        if (!await CanSendTo(c)) return Forbid();
        var existing = await Mine().AsNoTracking().FirstOrDefaultAsync(x => x.DeviceListingId == null && x.BuyerId == a && x.SellerId == b);
        if (existing != null) { await Reopen(existing.Id); return RedirectToAction(nameof(Index), new { id = existing.Id }); }
        db.ConnectConversations.Add(c);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            db.Entry(c).State = EntityState.Detached;
            existing = await Mine().AsNoTracking().FirstOrDefaultAsync(x => x.DeviceListingId == null && x.BuyerId == a && x.SellerId == b);
            if (existing == null) throw;
            return RedirectToAction(nameof(Index), new { id = existing.Id });
        }
        await Notify(c);
        return RedirectToAction(nameof(Index), new { id = c.Id });
    }
    private async Task Reopen(long id)
    {
        var uid = Uid;
        await Mine().Where(c=>c.Id==id && c.BuyerId==uid).ExecuteUpdateAsync(v=>v.SetProperty(c=>c.BuyerHidden,false));
        await Mine().Where(c=>c.Id==id && c.SellerId==uid).ExecuteUpdateAsync(v=>v.SetProperty(c=>c.SellerHidden,false));
    }
    [HttpPost]
    public async Task<IActionResult> ConversationPreference(long id, string operation)
    {
        var c=await Mine().AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id);
        if(c==null) return NotFound();
        var buyer=c.BuyerId==Uid;
        var q=Mine().Where(x=>x.Id==id);
        if(operation is "mute" or "unmute") {
            var mute=operation=="mute";
            if(buyer) await q.ExecuteUpdateAsync(v=>v.SetProperty(x=>x.BuyerMuted,mute));
            else await q.ExecuteUpdateAsync(v=>v.SetProperty(x=>x.SellerMuted,mute));
        } else if(operation=="delete") {
            var through=await db.ConnectMessages.Where(m=>m.ConversationId==id).MaxAsync(m=>(long?)m.Id)??0;
            if(buyer) await q.ExecuteUpdateAsync(v=>v.SetProperty(x=>x.BuyerHidden,true).SetProperty(x=>x.BuyerClearedThrough,x=>x.BuyerClearedThrough>through?x.BuyerClearedThrough:through));
            else await q.ExecuteUpdateAsync(v=>v.SetProperty(x=>x.SellerHidden,true).SetProperty(x=>x.SellerClearedThrough,x=>x.SellerClearedThrough>through?x.SellerClearedThrough:through));
        } else return BadRequest();
        try{await hub.Clients.User(Uid).SendAsync("ConnectChanged",id);}catch{/* Polling will refresh. */}
        return Ok();
    }
    [HttpGet]
    public async Task<IActionResult> Inbox()
    {
        var uid = Uid;
        var rows = await Mine().AsNoTracking().Where(c=> !(c.BuyerId==uid?c.BuyerHidden:c.SellerHidden) || db.ConnectMessages.Any(m=>m.ConversationId==c.Id && m.Id>(c.BuyerId==uid?c.BuyerClearedThrough:c.SellerClearedThrough))).Include(c => c.Listing).Include(c => c.Buyer).Include(c => c.Seller)
            .OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id).Take(100).ToListAsync();
        var ids = rows.Select(c => c.Id).ToArray();
        var unread = await db.ConnectMessages.Where(m => ids.Contains(m.ConversationId) && m.SenderId != uid && m.ReadAt == null && m.Id>(m.Conversation.BuyerId==uid?m.Conversation.BuyerClearedThrough:m.Conversation.SellerClearedThrough))
            .GroupBy(m => m.ConversationId).Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count);
        var listingIds = rows.Where(c => c.DeviceListingId.HasValue).Select(c => c.DeviceListingId!.Value).Distinct().ToArray();
        var visibleIds = await db.VisibleListings(uid).Where(d => listingIds.Contains(d.Id)).Select(d => d.Id).ToListAsync();
        return Json(rows.Select(c => new { c.Id, title = c.DeviceListingId.HasValue && !visibleIds.Contains(c.DeviceListingId.Value) ? "Listing no longer visible" : c.Listing?.Title ?? "Direct conversation", other = c.BuyerId == uid ? Label(c.Seller,c.Listing == null ? "Member" : "Seller") : Label(c.Buyer,c.Listing == null ? "Member" : "Buyer"), role = c.Listing == null ? "Friend chat" : c.BuyerId == uid ? "Buying" : "Selling", c.UpdatedAt, muted = c.BuyerId==uid?c.BuyerMuted:c.SellerMuted, unread = unread.GetValueOrDefault(c.Id) }));
    }
    [HttpGet]
    public async Task<IActionResult> Thread(long id, long? before = null, long? oldest = null)
    {
        var c = await Mine().AsNoTracking().Include(x => x.Listing).Include(x => x.Buyer).Include(x => x.Seller).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        var q = db.ConnectMessages.AsNoTracking().Where(m => m.ConversationId == id);
        var pending = await q.Where(m => m.Kind == "Offer" && m.OfferState == "Pending").OrderByDescending(m => m.Id).FirstOrDefaultAsync();
        var accepted = await q.Where(m => m.Kind == "Offer" && m.OfferState == "Accepted").OrderByDescending(m => m.Id).FirstOrDefaultAsync();
        var cleared = c.BuyerId==Uid?c.BuyerClearedThrough:c.SellerClearedThrough;
        q=q.Where(m=>m.Id>cleared);
        if (before.HasValue) q = q.Where(m => m.Id < before.Value);
        var messages = await q.OrderByDescending(m => m.Id).Take(101).Select(m => new { m.Id, m.SenderId, m.Kind, m.Body, m.Amount, m.OfferState, m.CreatedAt, m.ReadAt, m.UnsentAt }).ToListAsync();
        var peer = c.BuyerId == Uid ? c.Seller : c.Buyer;
        var unsentIds = oldest.HasValue ? await db.ConnectMessages.AsNoTracking().Where(m => m.ConversationId == id && m.Id >= oldest.Value && m.Kind == "Unsent").Select(m => m.Id).ToArrayAsync() : Array.Empty<long>();
        var closedOfferIds = oldest.HasValue ? await db.ConnectMessages.AsNoTracking()
            .Where(m => m.ConversationId == id && m.Id >= oldest.Value && m.Kind == "Offer" && m.OfferState == "Closed")
            .Select(m => m.Id).ToArrayAsync() : Array.Empty<long>();
        var more = messages.Count > 100;
        var blocked=await db.IsBlocked(Uid,peer.Id);
        var uid = Uid;
        var listingCard = c.DeviceListingId == null ? null : await db.VisibleListings(uid).AsNoTracking()
            .Where(d => d.Id == c.DeviceListingId)
            .Select(d => new { d.Id, d.Title, d.Brand, d.Model, d.Category, d.Condition, d.ExpectedPrice, d.Status, d.SellerId,
                photo = d.Photos.OrderByDescending(p => p.IsPrimary).ThenBy(p => p.DisplayOrder).Select(p => p.FilePath).FirstOrDefault() })
            .FirstOrDefaultAsync();
        var listingVisible = c.DeviceListingId == null || listingCard != null;
        var buyerCanSee = c.DeviceListingId == null || await db.VisibleListings(c.BuyerId).AnyAsync(d => d.Id == c.DeviceListingId);
        var canWrite = await CanWrite();
        var canManageListing = listingCard != null && listingCard.SellerId == uid && c.SellerId == uid && canWrite &&
            (listingCard.Status is "Available" or "Sold");
        object? Offer(ConnectMessage? m) => m == null ? null : new { m.Id, m.Amount, mine = m.SenderId == uid, m.OfferState };
        return Json(new { c.Id, clearedThrough=cleared, muted=c.BuyerId==uid?c.BuyerMuted:c.SellerMuted, listingId = listingCard?.Id, title = !listingVisible ? "Listing no longer visible" : listingCard?.Title ?? "Direct conversation", price = listingCard?.ExpectedPrice, listingStatus = listingCard?.Status, status = listingVisible && buyerCanSee ? listingCard?.Status : "Hidden", listingCard = listingCard == null ? null : new { listingCard.Title, listingCard.Brand, listingCard.Model, listingCard.Category, listingCard.Condition, listingCard.photo }, canManageListing, direct = c.DeviceListingId == null, canSend = await CanSendTo(c) && canWrite, otherId = peer.Id,
            other = Label(peer,c.Listing == null ? "Member" : c.BuyerId == uid ? "Seller" : "Buyer"), otherEmail = peer.ShareConnectEmail && !blocked ? peer.Email : null, otherEmailVerified = peer.ShareConnectEmail && peer.EmailConfirmed && !blocked, role = c.Listing == null ? "Friend chat" : c.BuyerId == uid ? "Buying" : "Selling", pending = Offer(pending), accepted = Offer(accepted), more, unsentIds, closedOfferIds,
            messages = messages.Take(100).Reverse().Select(m => new { m.Id, mine = m.SenderId == uid, m.Kind, m.Body, m.Amount, m.OfferState, m.CreatedAt, m.UnsentAt, photoUrl = m.Kind == "Photo" ? Url.Action(nameof(Photo), new { id = m.Id }) : null, read = m.ReadAt != null }) });
    }
    [HttpPost]
    public async Task<IActionResult> Read(long id, long through)
    {
        var c = await Mine().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        var uid = Uid;
        var changed = await db.ConnectMessages.Where(m => m.ConversationId == id && m.Id <= through && m.SenderId != uid && m.ReadAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.ReadAt, (DateTime?)DateTime.UtcNow));
        if (changed > 0) await Notify(c);
        return Ok();
    }
    [HttpPost]
    public async Task<IActionResult> Send(long id, string? body)
    {
        if (!await CanWrite()) return Forbid();
        body = body?.Trim();
        if (string.IsNullOrWhiteSpace(body) || body.Length > 2000) return BadRequest("Write 1–2000 characters.");
        var c = await Mine().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        if (!await CanSendTo(c)) return Forbid();
        db.ConnectMessages.Add(new ConnectMessage { ConversationId = id, SenderId = Uid, Body = body });
        return await Commit(c);
    }
    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var uid = Uid;
        var q = db.ConnectMessages.AsNoTracking().Where(m => m.SenderId != uid && (m.Conversation.BuyerId == uid || m.Conversation.SellerId == uid) && m.Id>(m.Conversation.BuyerId==uid?m.Conversation.BuyerClearedThrough:m.Conversation.SellerClearedThrough));
        var unread = await q.CountAsync(m => m.ReadAt == null);
        var visibleListings = db.VisibleListings(uid);
        var items = await q.OrderByDescending(m => m.Id).Take(30).Select(m => new {
            m.Id, m.ConversationId, m.Kind, m.CreatedAt, read = m.ReadAt != null, muted = (m.Conversation.BuyerId==uid?m.Conversation.BuyerMuted:m.Conversation.SellerMuted) || db.NexoraBlocks.Any(b=>(b.BlockerId==uid&&b.BlockedId==m.SenderId)||(b.BlockedId==uid&&b.BlockerId==m.SenderId)),
            title = m.Conversation.Listing == null ? "Direct conversation" : visibleListings.Any(d => d.Id == m.Conversation.DeviceListingId) ? m.Conversation.Listing.Title : "Listing no longer visible",
            category = m.Conversation.Listing == null ? "Direct" : visibleListings.Any(d => d.Id == m.Conversation.DeviceListingId) ? m.Conversation.Listing.Category : "Direct",
            other = m.Conversation.BuyerId == uid ? m.Conversation.Seller.DisplayName : m.Conversation.Buyer.DisplayName,
            role = m.Conversation.Listing == null ? "Member" : m.Conversation.BuyerId == uid ? "Seller" : "Buyer"
        }).ToListAsync();
        // One current-interest group per owned listing. Never include login email or private profile data.
        var groups = await db.Database.SqlQuery<InterestNotificationRow>($"""
            WITH grouped AS (
                SELECT d."Id" AS "ListingId", d."Title", d."Category",
                       COUNT(*)::int AS "Count", MAX(i."CreatedAt") AS "CreatedAt"
                FROM "DeviceListings" d JOIN "ListingInterests" i ON i."DeviceListingId" = d."Id"
                WHERE d."SellerId" = {uid} AND i."UserId" <> {uid}
                GROUP BY d."Id", d."Title", d."Category"
            ), decorated AS (
                SELECT g.*, latest."DisplayName" AS "Other",
                    COALESCE(r."ReadThrough" >= g."CreatedAt", false) AS "IsRead"
                FROM grouped g
                JOIN LATERAL (
                    SELECT u."DisplayName" FROM "ListingInterests" i
                    JOIN "AspNetUsers" u ON u."Id" = i."UserId"
                    WHERE i."DeviceListingId" = g."ListingId" AND i."UserId" <> {uid}
                    ORDER BY i."CreatedAt" DESC, i."UserId" ASC LIMIT 1
                ) latest ON true
                LEFT JOIN "ListingInterestNotificationReads" r
                    ON r."DeviceListingId" = g."ListingId" AND r."SellerId" = {uid}
            )
            SELECT *, COUNT(*) FILTER (WHERE NOT "IsRead") OVER () AS "UnreadGroups"
            FROM decorated ORDER BY "CreatedAt" DESC, "ListingId" DESC LIMIT 30
            """).ToListAsync();
        var preferences = await db.Users.AsNoTracking().Where(u => u.Id == uid).Select(u => new { u.MuteMessagePopups, u.MuteInterestPopups }).SingleAsync();
        return Json(new { unread = unread + (groups.FirstOrDefault()?.UnreadGroups ?? 0), items, preferences,
            interests = groups.Select(g => new { id = "interest:" + g.ListingId, listingId = g.ListingId,
                kind = "Interest", g.Title, g.Category, other = string.IsNullOrWhiteSpace(g.Other) ? "A member" : g.Other,
                g.Count, createdAt = g.CreatedAt.ToString("O", System.Globalization.CultureInfo.InvariantCulture), read = g.IsRead }) });
    }
    [HttpPost]
    public async Task<IActionResult> OpenInterestNotification(int listingId, DateTimeOffset through)
    {
        if (!ModelState.IsValid || through == default) return BadRequest();
        var uid = Uid;
        if (!await db.DeviceListings.AnyAsync(d => d.Id == listingId && d.SellerId == uid)) return NotFound();
        var observed = through.UtcDateTime;
        // Advance only to an interest actually present at or before the displayed watermark.
        // A newer interest arriving while the dropdown is open stays unread.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "ListingInterestNotificationReads" ("DeviceListingId", "SellerId", "ReadThrough")
            SELECT d."Id", {uid}, MAX(i."CreatedAt")
            FROM "DeviceListings" d JOIN "ListingInterests" i ON i."DeviceListingId" = d."Id"
            WHERE d."Id" = {listingId} AND d."SellerId" = {uid} AND i."UserId" <> {uid}
              AND i."CreatedAt" <= {observed}
            GROUP BY d."Id"
            ON CONFLICT ("DeviceListingId", "SellerId") DO UPDATE
            SET "ReadThrough" = GREATEST("ListingInterestNotificationReads"."ReadThrough", EXCLUDED."ReadThrough")
            """);
        try { await hub.Clients.User(uid).SendAsync("ConnectChanged"); }
        catch (Exception ex) { logger.LogWarning(ex, "Interest read notification failed; polling will refresh."); }
        return RedirectToAction("Details", "DeviceListings", new { id = listingId });
    }
    [HttpPost]
    public async Task<IActionResult> ShareEmail(bool share = false)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        user.ShareConnectEmail = share;
        var result = await users.UpdateAsync(user);
        TempData[result.Succeeded ? "ProfileSuccess" : "ProfileError"] = result.Succeeded ? "Contact privacy updated." : "Could not update contact privacy.";
        return RedirectToAction("Index", "Profile");
    }
    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> SendPhoto(long id, IFormFile? photo, string? body)
    {
        if (!await CanWrite()) return Forbid();
        var c = await Mine().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        if (!await CanSendTo(c)) return Forbid();
        body = body?.Trim() ?? "";
        if (body.Length > 2000 || photo == null || photo.Length < 16 || photo.Length > MaxPhoto) return BadRequest("Choose a JPG, PNG, WebP or GIF photo up to 5 MB; caption max 2000 characters.");
        using var ms = new MemoryStream();
        await photo.CopyToAsync(ms, HttpContext.RequestAborted);
        if (ms.Length > MaxPhoto) return BadRequest("Photo is too large.");
        var bytes = ms.ToArray();
        var mime = ImageMime(bytes);
        if (mime == null) return BadRequest("Unsupported photo format. Use JPG, PNG, WebP or GIF.");
        db.ConnectMessages.Add(new ConnectMessage { ConversationId = id, SenderId = Uid, Kind = "Photo", Body = body, PhotoBytes = bytes, PhotoContentType = mime });
        return await Commit(c);
    }
    private static string? ImageMime(byte[] b)
    {
        if (b.Length < 16) return null;
        if ((b.AsSpan(0,6).SequenceEqual("GIF87a"u8) || b.AsSpan(0,6).SequenceEqual("GIF89a"u8)) && b[^1]==0x3b) {
            int w=b[6]+256*b[7], h=b[8]+256*b[9];
            return w>0 && h>0 && w<=2048 && h<=2048 ? "image/gif" : null;
        }
        if (b[0] == 255 && b[1] == 216 && b[2] == 255 && b[^2] == 255 && b[^1] == 217) return "image/jpeg";
        if (b.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) return "image/png";
        if (b.AsSpan(0,4).SequenceEqual("RIFF"u8) && b.AsSpan(8,4).SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
    [HttpGet]
    public async Task<IActionResult> Photo(long id)
    {
        var uid = Uid;
        var photo = await db.ConnectMessages.AsNoTracking().Where(m => m.Id == id && m.Kind == "Photo" && (m.Conversation.BuyerId == uid || m.Conversation.SellerId == uid) && m.Id>(m.Conversation.BuyerId==uid?m.Conversation.BuyerClearedThrough:m.Conversation.SellerClearedThrough)).Select(m => new { m.PhotoBytes, m.PhotoContentType }).FirstOrDefaultAsync();
        if (photo?.PhotoBytes == null || photo.PhotoContentType is not ("image/jpeg" or "image/png" or "image/webp" or "image/gif")) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return File(photo.PhotoBytes, photo.PhotoContentType);
    }
    [HttpPost]
    public async Task<IActionResult> Unsend(long id, long messageId)
    {
        if (!await CanWrite()) return Forbid();
        var c = await Mine().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        var m = await db.ConnectMessages.FirstOrDefaultAsync(x => x.Id == messageId && x.ConversationId == id && x.SenderId == Uid);
        if (m == null) return NotFound();
        if (m.Kind == "Unsent") return Ok();
        if (m.Kind != "Text" && m.Kind != "Photo" && m.Kind != "Gif") return BadRequest("Offers and deal history cannot be unsent.");
        m.Kind = "Unsent"; m.Body = ""; m.PhotoBytes = null; m.PhotoContentType = null; m.UnsentAt = DateTime.UtcNow;
        return await Commit(c);
    }
    [HttpPost]
    public async Task<IActionResult> Offer(long id, long? offerId, string operation, long? amount)
    {
        if (!await CanWrite()) return Forbid();
        var reference = await Mine().AsNoTracking().Where(x => x.Id == id).Select(x => new { x.DeviceListingId }).FirstOrDefaultAsync();
        if (reference == null) return NotFound();
        if (!reference.DeviceListingId.HasValue) return Conflict("A direct chat has no listing offer.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var listingId = reference.DeviceListingId.Value;
        // Serialize offer changes with SetAvailability on the same listing row.
        await db.DeviceListings.FromSqlInterpolated($"SELECT * FROM \"DeviceListings\" WHERE \"Id\" = {listingId} FOR UPDATE")
            .AsNoTracking().ToListAsync();
        var c = await Mine().Include(x => x.Listing).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        if (!await CanSendTo(c)) return Forbid();
        if (c.Listing == null || c.Listing.Status != "Available" || c.Listing.SellerId != c.SellerId) return Conflict("Listing is no longer available for offers.");
        if (!await db.VisibleListings(c.BuyerId).AnyAsync(d => d.Id == c.DeviceListingId)) return Conflict("Listing is no longer visible to the buyer.");
        var offers = db.ConnectMessages.Where(m => m.ConversationId == id && m.Kind == "Offer");
        if (await offers.AnyAsync(m => m.OfferState == "Accepted")) return Conflict("A price has already been agreed in this conversation.");
        var pending = await offers.SingleOrDefaultAsync(m => m.OfferState == "Pending");
        if (operation == "new" || operation == "counter")
        {
            if (amount == null || amount <= 0 || amount > 100_000_000_000L) return BadRequest("Enter a whole MMK amount from 1 to 100,000,000,000.");
            if (operation == "new")
            {
                if (pending != null || c.BuyerId != Uid) return Conflict("Only the buyer can start a new offer when none is pending.");
            }
            else
            {
                if (pending == null || pending.Id != offerId || pending.SenderId == Uid) return Conflict("This offer is no longer available to counter.");
                pending.OfferState = "Countered";
            }
            db.ConnectMessages.Add(new ConnectMessage { ConversationId = id, SenderId = Uid, Kind = "Offer", Amount = amount.Value, OfferState = "Pending" });
        }
        else
        {
            if (pending == null || pending.Id != offerId) return Conflict("This offer is no longer pending.");
            if (operation == "withdraw" && pending.SenderId == Uid) pending.OfferState = "Withdrawn";
            else if (operation == "accept" && pending.SenderId != Uid) pending.OfferState = "Accepted";
            else if (operation == "decline" && pending.SenderId != Uid) pending.OfferState = "Declined";
            else return BadRequest("Action not allowed for this offer.");
            db.ConnectMessages.Add(new ConnectMessage { ConversationId = id, SenderId = Uid, Kind = "Event", Body = $"Offer {pending.Amount:N0} MMK — {pending.OfferState.ToLowerInvariant()}." });
        }
        return await Commit(c, tx);
    }
    private async Task<IActionResult> Commit(ConnectConversation c, Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null)
    {
        var newMessages=db.ChangeTracker.Entries<ConnectMessage>().Where(e=>e.State==EntityState.Added).Select(e=>e.Entity).ToArray();
        c.Revision++;
        c.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); if (tx != null) await tx.CommitAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("Conversation changed. Refresh and try again."); }
        await Notify(c);
        if(c.DeviceListingId==null){var push=HttpContext.RequestServices.GetRequiredService<Marketplace.Web.Services.NexoraPushQueue>();foreach(var m in newMessages)if(m.Kind is "Text" or "Photo" or "Gif")push.Enqueue(m.Id);}
        return Ok();
    }
}
