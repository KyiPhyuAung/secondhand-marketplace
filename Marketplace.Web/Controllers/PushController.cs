using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;
using Marketplace.Web.Services;
namespace Marketplace.Web.Controllers;
[Authorize,AutoValidateAntiforgeryToken,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class PushController(ApplicationDbContext db,UserManager<ApplicationUser> users,IConfiguration config):Controller
{
    private string Uid=>users.GetUserId(User)!;
    private bool Secure=>Request.IsHttps||Request.Host.Host=="localhost";
    [HttpGet] public async Task<IActionResult> Status()
    {
        var device=Request.Cookies[NexoraPushConfig.CookieName];
        return Json(new{enabled=Secure&&NexoraPushConfig.Enabled(config),publicKey=Secure?config["Nexora:Push:PublicKey"]:null,registered=device!=null&&await db.NexoraPushDevices.AnyAsync(d=>d.UserId==Uid&&d.DeviceId==device)});
    }
    [HttpPost] public async Task<IActionResult> Enable(string endpoint,string p256dh,string auth)
    {
        if(!Secure||!NexoraPushConfig.Enabled(config)||!NexoraPushConfig.AllowedEndpoint(endpoint)||!NexoraPushConfig.Key(p256dh,65)||!NexoraPushConfig.Key(auth,16))return BadRequest("Unsupported push subscription.");
        var device=Request.Cookies[NexoraPushConfig.CookieName];
        if(!Guid.TryParseExact(device,"N",out _))device=Guid.NewGuid().ToString("N");
        var existing=await db.NexoraPushDevices.FindAsync(endpoint);
        if(existing!=null&&existing.UserId!=Uid)return Conflict("Subscription already registered to another account. Sign out and revoke the old device subscription.");
        if(existing==null&&await db.NexoraPushDevices.CountAsync(d=>d.UserId==Uid)>=5)return BadRequest("Limit of five devices. Disable all devices first.");
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.NexoraPushDevices.Where(d=>d.UserId==Uid&&d.DeviceId==device&&d.Endpoint!=endpoint).ExecuteDeleteAsync();
        if(existing==null)db.NexoraPushDevices.Add(new NexoraPushDevice{Endpoint=endpoint,UserId=Uid,DeviceId=device!,P256dh=p256dh,Auth=auth});
        else{existing.DeviceId=device!;existing.P256dh=p256dh;existing.Auth=auth;existing.UpdatedAt=DateTime.UtcNow;}
        await db.SaveChangesAsync();await tx.CommitAsync();
        Response.Cookies.Append(NexoraPushConfig.CookieName,device!,new CookieOptions{HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Strict,MaxAge=TimeSpan.FromDays(365),IsEssential=true});
        return Ok();
    }
    [HttpPost] public async Task<IActionResult> Disable(bool all=false)
    {
        var device=Request.Cookies[NexoraPushConfig.CookieName];
        await db.NexoraPushDevices.Where(d=>d.UserId==Uid&&(all||d.DeviceId==device)).ExecuteDeleteAsync();
        Response.Cookies.Delete(NexoraPushConfig.CookieName);return Ok();
    }
}
