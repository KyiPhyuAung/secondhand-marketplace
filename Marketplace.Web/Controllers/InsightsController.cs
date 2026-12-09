using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;

namespace Marketplace.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InsightsController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int days = 7, CancellationToken ct = default)
    {
        var uid = users.GetUserId(User);
        if (uid is null) return Challenge();
        days = days == 30 ? 30 : 7;
        var today = DateTime.UtcNow.Date;
        var start = today.AddDays(1 - days);
        var end = today.AddDays(1);
        var listings = db.DeviceListings.AsNoTracking().Where(x => x.SellerId == uid);
        var interests = db.ListingInterests.AsNoTracking().Where(x => listings.Any(d => d.Id == x.DeviceListingId));
        var conversations = db.ConnectConversations.AsNoTracking().Where(x => x.SellerId == uid && x.DeviceListingId != null);
        var messages = db.ConnectMessages.AsNoTracking().Where(x => x.Conversation.SellerId == uid && x.Conversation.DeviceListingId != null);
        var incoming = messages.Where(x => x.SenderId == x.Conversation.BuyerId);
        var offers = incoming.Where(x => x.Kind == "Offer");
        var buyerMessages = incoming.Where(x => x.Kind == "Text" || x.Kind == "Photo" || x.Kind == "Gif");
        // Only aggregate scalar columns. Do not load private message bodies or photo bytes.
        var listingDays = await listings.Where(x => x.CreatedAt >= start && x.CreatedAt < end).GroupBy(x => x.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var interestDays = await interests.Where(x => x.CreatedAt >= start && x.CreatedAt < end).GroupBy(x => x.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var messageDays = await buyerMessages.Where(x => x.CreatedAt >= start && x.CreatedAt < end).GroupBy(x => x.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var offerDays = await offers.Where(x => x.CreatedAt >= start && x.CreatedAt < end).GroupBy(x => x.CreatedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var trend = Enumerable.Range(0, days).Select(i => {
            var day = start.AddDays(i);
            return new InsightsDay(day, listingDays.Where(x => x.Day.Date == day).Sum(x => x.Count), interestDays.Where(x => x.Day.Date == day).Sum(x => x.Count), messageDays.Where(x => x.Day.Date == day).Sum(x => x.Count), offerDays.Where(x => x.Day.Date == day).Sum(x => x.Count));
        }).ToList();
        var top = await listings.Select(d => new { d.Id, d.Title, d.Status, Interests = interests.Count(i => i.DeviceListingId == d.Id), Offers = offers.Count(o => o.Conversation.DeviceListingId == d.Id) })
            .OrderByDescending(x => x.Interests).ThenByDescending(x => x.Offers).ThenBy(x => x.Id).Take(10).ToListAsync(ct);
        return View(new InsightsViewModel {
            Days = days, TotalListings = await listings.CountAsync(ct), Available = await listings.CountAsync(x => x.Status == "Available", ct),
            Sold = await listings.CountAsync(x => x.Status == "Sold", ct),
            Saved = await db.ListingInterests.CountAsync(x => x.UserId == uid, ct), Interests = await interests.CountAsync(ct), Conversations = await conversations.CountAsync(ct),
            Unread = await incoming.CountAsync(x => x.ReadAt == null && x.Kind != "Unsent", ct), PendingBuyerOffers = await offers.CountAsync(x => x.OfferState == "Pending" && x.Conversation.Listing != null && x.Conversation.Listing.Status == "Available", ct),
            Agreements = await conversations.CountAsync(c => messages.Any(m => m.ConversationId == c.Id && m.Kind == "Offer" && m.OfferState == "Accepted"), ct), Trend = trend, Top = top.Select(x => new InsightsListing(x.Id, x.Title, x.Status, x.Interests, x.Offers)).ToList()
        });
    }
}
