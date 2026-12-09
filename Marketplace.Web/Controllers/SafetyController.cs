using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Hubs;
using Marketplace.Web.Models;
namespace Marketplace.Web.Controllers;
[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public sealed class SafetyController(ApplicationDbContext db, UserManager<ApplicationUser> users, IHubContext<ConnectHub> hub) : Controller
{
    private string Uid => users.GetUserId(User)!;
    [HttpGet] public async Task<IActionResult> Index(string? id = null)
    {
        ViewBag.Target = id == Uid ? null : id;
        var blocked = await db.Users.AsNoTracking().Where(u => db.NexoraBlocks.Any(b => b.BlockerId == Uid && b.BlockedId == u.Id)).Select(u => new MemberCard(u.Id,u.DisplayName ?? "Member",u.CreatedAt,u.EmailConfirmed,u.IsSuspended)).ToListAsync();
        var reports = await db.NexoraReports.AsNoTracking().Where(r => r.ReporterId == Uid).OrderByDescending(r=>r.Id).Take(50).ToListAsync();
        return View(new SafetyPage(blocked,reports));
    }
    [HttpPost] public async Task<IActionResult> Block(string id)
    {
        if (id == Uid || !await db.Users.AnyAsync(u=>u.Id==id)) return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"NexoraBlocks\" (\"BlockerId\",\"BlockedId\",\"CreatedAt\") VALUES ({Uid},{id},{DateTime.UtcNow}) ON CONFLICT DO NOTHING");
        await db.NexoraFriendships.Where(f=>(f.UserAId==Uid&&f.UserBId==id)||(f.UserAId==id&&f.UserBId==Uid)).ExecuteDeleteAsync();
        await tx.CommitAsync();
        try{await hub.Clients.Users(new[]{Uid,id}).SendAsync("ConnectChanged");}catch{/* Polling will refresh. */}
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Unblock(string id)
    {
        await db.NexoraBlocks.Where(b=>b.BlockerId==Uid&&b.BlockedId==id).ExecuteDeleteAsync();
        try{await hub.Clients.Users(new[]{Uid,id}).SendAsync("ConnectChanged");}catch{/* Polling will refresh. */}
        return RedirectToAction(nameof(Index));
    }
    [HttpPost] public async Task<IActionResult> Report(string id,string reason,string? details)
    {
        if (id==Uid || !await db.Users.AnyAsync(u=>u.Id==id) || reason is not ("Scam" or "Harassment" or "Spam" or "Other") || (details?.Length??0)>1000) return BadRequest();
        var since=DateTime.UtcNow.AddMinutes(-10);
        if (await db.NexoraReports.AnyAsync(r=>r.ReporterId==Uid&&r.ReportedId==id&&r.CreatedAt>=since)) return BadRequest("A recent report already exists.");
        db.NexoraReports.Add(new NexoraReport{ReporterId=Uid,ReportedId=id,Reason=reason,Details=details?.Trim()??""});
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Index));
    }
    [Authorize(Roles="SuperAdmin,Admin"),HttpGet] public async Task<IActionResult> Reports() => View(await db.NexoraReports.AsNoTracking().OrderByDescending(r=>r.Id).Take(200).ToListAsync());
}
