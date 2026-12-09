using System.Net;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;
using WebPush;
namespace Marketplace.Web.Services;
public static class NexoraPushConfig
{
    public const string CookieName="Nexora.PushDevice";
    public static bool Enabled(IConfiguration c) => !string.IsNullOrWhiteSpace(c["Nexora:Push:PublicKey"]) && !string.IsNullOrWhiteSpace(c["Nexora:Push:PrivateKey"]) && !string.IsNullOrWhiteSpace(c["Nexora:Push:Subject"]);
    public static bool AllowedEndpoint(string? s)
    {
        if(string.IsNullOrEmpty(s)||s.Length>2048||!Uri.TryCreate(s,UriKind.Absolute,out var u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length>0||u.Fragment.Length>0)return false;
        return u.IdnHost is "fcm.googleapis.com" or "updates.push.services.mozilla.com" or "web.push.apple.com";
    }
    public static bool Key(string? s,int bytes)
    {
        if(string.IsNullOrEmpty(s)||s.Length>128||!s.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-'||c=='_'))return false;
        try{var v=s.Replace('-','+').Replace('_','/');return Convert.FromBase64String(v.PadRight((v.Length+3)/4*4,'=')).Length==bytes;}catch{return false;}
    }
}
public sealed class NexoraPushQueue
{
    internal readonly Channel<long> Queue=Channel.CreateBounded<long>(new BoundedChannelOptions(256){FullMode=BoundedChannelFullMode.DropOldest,SingleReader=true});
    public void Enqueue(long id)=>Queue.Writer.TryWrite(id);
}
public sealed class NexoraPushWorker(NexoraPushQueue queue,IServiceScopeFactory scopes,IConfiguration config,ILogger<NexoraPushWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(6)};
        var client=new WebPushClient(http);
        await foreach(var id in queue.Queue.Reader.ReadAllAsync(stop)){
            if(!NexoraPushConfig.Enabled(config))continue;
            try{
                using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var m=await db.ConnectMessages.AsNoTracking().Include(x=>x.Conversation).FirstOrDefaultAsync(x=>x.Id==id && x.ReadAt==null && (x.Kind=="Text"||x.Kind=="Photo"||x.Kind=="Gif"),stop);
                if(m==null||m.Conversation.DeviceListingId!=null)continue;
                var c=m.Conversation;var recipient=c.BuyerId==m.SenderId?c.SellerId:c.BuyerId;
                if(c.BuyerId==recipient?c.BuyerMuted||m.Id<=c.BuyerClearedThrough:c.SellerMuted||m.Id<=c.SellerClearedThrough)continue;
                var (a,b)=NexoraFriendship.Pair(recipient,m.SenderId);
                if(await db.IsBlocked(a,b)||!await db.NexoraFriendships.AnyAsync(f=>f.UserAId==a&&f.UserBId==b&&f.Accepted,stop))continue;
                if(!await db.Users.AnyAsync(u=>u.Id==recipient&&!u.MuteMessagePopups&&!u.IsSuspended&&(u.SuspendedUntil==null||u.SuspendedUntil<=DateTime.UtcNow),stop))continue;
                var devices=await db.NexoraPushDevices.AsNoTracking().Where(x=>x.UserId==recipient).OrderByDescending(x=>x.UpdatedAt).Take(5).ToListAsync(stop);
                var vapid=new VapidDetails(config["Nexora:Push:Subject"]!,config["Nexora:Push:PublicKey"]!,config["Nexora:Push:PrivateKey"]!);
                var payload=System.Text.Json.JsonSerializer.Serialize(new{conversationId=c.Id});
               
                foreach(var d in devices){if(!NexoraPushConfig.AllowedEndpoint(d.Endpoint))continue;
                    try{await client.SendNotificationAsync(new PushSubscription(d.Endpoint,d.P256dh,d.Auth),payload,vapid);}
                    catch(WebPushException ex) when(ex.StatusCode==HttpStatusCode.Gone||ex.StatusCode==HttpStatusCode.NotFound){await db.NexoraPushDevices.Where(x=>x.Endpoint==d.Endpoint&&x.UserId==recipient).ExecuteDeleteAsync(stop);}
                    catch(Exception){logger.LogWarning("Web push delivery failed for one device. No private payload logged.");}
                }
            }catch(OperationCanceledException) when(stop.IsCancellationRequested){break;}
            catch(Exception){logger.LogWarning("Web push job could not be delivered; in-app history is retained.");}
        }
    }
}
