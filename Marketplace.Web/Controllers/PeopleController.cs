using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;
using Npgsql;

namespace Marketplace.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PeopleController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    private string Uid => users.GetUserId(User)!;
    private static MemberCard Card(ApplicationUser u) => new(u.Id, string.IsNullOrWhiteSpace(u.DisplayName) ? "Nexora member" : u.DisplayName, u.CreatedAt, u.EmailConfirmed, u.IsSuspended || u.SuspendedUntil > DateTime.UtcNow);
    private async Task<bool> Active(string id) => await db.Users.AnyAsync(u => u.Id == id && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= DateTime.UtcNow));
    private IQueryable<NexoraFriendship> Mine() => db.NexoraFriendships.Where(f => f.UserAId == Uid || f.UserBId == Uid);
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        page = Math.Clamp(page, 1, 1000); q = (q ?? "").Trim(); if (q.Length > 80) q = q[..80];
        var query = db.Users.AsNoTracking().Where(u => u.Id != Uid && !u.HideFromPeople && !db.NexoraBlocks.Any(b=>(b.BlockerId==Uid&&b.BlockedId==u.Id)||(b.BlockerId==u.Id&&b.BlockedId==Uid)) && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= DateTime.UtcNow));
        if (q.Length > 0) query = query.Where(u => u.DisplayName != null && EF.Functions.ILike(u.DisplayName, "%" + q + "%"));
        var people = await query.OrderBy(u => u.DisplayName).ThenBy(u => u.Id).Skip((page-1)*24).Take(25).ToListAsync();
        var connections = await Mine().AsNoTracking().Include(f => f.UserA).Include(f => f.UserB).OrderByDescending(f => f.CreatedAt).Take(500).ToListAsync();
        MemberCard Peer(NexoraFriendship f) => Card(f.UserAId == Uid ? f.UserB : f.UserA);
        return View(new PeoplePage(q, page, people.Count > 24, people.Take(24).Select(Card).ToList(), connections.Where(f => !f.Accepted && f.RequestedById != Uid).Select(Peer).ToList(), connections.Where(f => !f.Accepted && f.RequestedById == Uid).Select(Peer).ToList(), connections.Where(f => f.Accepted).Select(Peer).ToList()));
    }
    [HttpGet]
    public async Task<IActionResult> Member(string? id, int page = 1)
    {
        if (string.IsNullOrWhiteSpace(id)) id = Uid;
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (u == null) return NotFound();
        var blocked = id != Uid && await db.IsBlocked(Uid,id);
        var own = id == Uid; var relationship = "None";
        if (!own) {
            var (a,b) = NexoraFriendship.Pair(Uid,id);
            var f = await Mine().AsNoTracking().FirstOrDefaultAsync(f => f.UserAId == a && f.UserBId == b);
            if (f != null) relationship = f.Accepted ? "Friends" : f.RequestedById == Uid ? "Outgoing" : "Incoming";
        }
        page = Math.Clamp(page,1,1000);
        var listings = db.VisibleListings(Uid).AsNoTracking().Where(d => d.SellerId == id);
        var active = listings.Where(d => d.Status == "Available");
        var count = await active.CountAsync(); var sold = await listings.CountAsync(d => d.Status == "Sold");
        var cards = await active.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).Skip((page-1)*24).Take(24)
            .Select(d => new MemberListing(d.Id,d.Title,d.Category,d.Condition,d.ExpectedPrice,d.Photos.OrderByDescending(p => p.IsPrimary).ThenBy(p => p.DisplayOrder).Select(p => p.FilePath).FirstOrDefault())).ToListAsync();
        var showDetails = own || u.ProfileAudience == 0 || (u.ProfileAudience == 1 && relationship == "Friends");
        return View(new MemberProfile(Card(u),relationship,own,count,sold,cards,page,showDetails && !blocked,!u.DisableFriendRequests && !blocked));
    }
    [HttpGet]
    public async Task<IActionResult> PendingCount() => Json(new { count = await Mine().CountAsync(f => !f.Accepted && f.RequestedById != Uid) });
    [HttpPost]
    public async Task<IActionResult> Friendship(string id, string operation)
    {
        if (string.IsNullOrWhiteSpace(id) || id == Uid) return BadRequest();
        if (!await Active(Uid)) return Forbid();
        if (await db.IsBlocked(Uid,id)) return Forbid();
        var (a,b) = NexoraFriendship.Pair(Uid,id);
        var pair = Mine().Where(f => f.UserAId == a && f.UserBId == b);
        if (operation == "request") {
            if (!await Active(id)) return BadRequest("This account is not available for new connections.");
            if (!await db.Users.AnyAsync(u => u.Id == id && !u.DisableFriendRequests)) return Forbid();
            // Idempotent insert. A crossed request does not silently accept a friendship.
            var now = DateTime.UtcNow;
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "NexoraFriendships" ("UserAId","UserBId","RequestedById","Accepted","CreatedAt")
                SELECT {a},{b},{Uid},FALSE,{now} WHERE EXISTS (SELECT 1 FROM "AspNetUsers" u WHERE u."Id" = {id} AND NOT u."DisableFriendRequests") ON CONFLICT ("UserAId","UserBId") DO NOTHING
                """);
        } else if (operation == "accept") {
            if (!await Active(id)) return BadRequest("This account is not available.");
            var changed = await pair.Where(f => !f.Accepted && f.RequestedById == id).ExecuteUpdateAsync(set => set.SetProperty(f => f.Accepted,true).SetProperty(f => f.AcceptedAt,(DateTime?)DateTime.UtcNow));
            if (changed == 0) return Conflict("This request is no longer pending.");
        } else if (operation == "decline") {
            await pair.Where(f => !f.Accepted && f.RequestedById == id).ExecuteDeleteAsync();
        } else if (operation == "cancel") {
            await pair.Where(f => !f.Accepted && f.RequestedById == Uid).ExecuteDeleteAsync();
        } else if (operation == "remove") {
            await pair.Where(f => f.Accepted).ExecuteDeleteAsync();
        } else return BadRequest();
        return RedirectToAction(nameof(Member),new { id });
    }
}
