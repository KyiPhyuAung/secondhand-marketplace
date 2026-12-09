using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;

namespace Marketplace.Web.Hubs;

[Authorize]
public sealed class ConnectHub(ApplicationDbContext db) : Hub
{
    // Browser WebSockets must originate from this application. Non-browser clients
    // still require authentication and participant authorization below.
    public override async Task OnConnectedAsync()
    {
        var request = Context.GetHttpContext()?.Request;
        if (request != null && request.Headers.TryGetValue("Origin", out var origins))
        {
            if (origins.Count != 1 ||
                !Uri.TryCreate(origins[0], UriKind.Absolute, out var origin) ||
                !Uri.TryCreate($"{request.Scheme}://{request.Host}", UriKind.Absolute, out var expected) ||
                Uri.Compare(origin, expected, UriComponents.SchemeAndServer,
                    UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) != 0)
            {
                Context.Abort();
                return;
            }
        }
        await base.OnConnectedAsync();
    }

    // Ephemeral presence only: no draft content, message inserts or offer changes.
    public async Task SetTyping(long conversationId, bool active)
    {
        var uid = Context.UserIdentifier;
        if (string.IsNullOrWhiteSpace(uid) || conversationId <= 0) return;
        var now = DateTime.UtcNow;
        if (active)
        {
            // Limit positive events per connection, including invalid IDs.
            if (Context.Items.TryGetValue("typing.last", out var value) &&
                value is DateTime last && now - last < TimeSpan.FromMilliseconds(750)) return;
            Context.Items["typing.last"] = now;
        }
        else if (!Context.Items.TryGetValue("typing.active", out var current) ||
                 current is not long previous || previous != conversationId) return;

        var ct = Context.ConnectionAborted;
        var peer = await db.ConnectConversations.AsNoTracking()
            .Where(c => c.Id == conversationId && (c.BuyerId == uid || c.SellerId == uid))
            .Select(c => new { Peer = c.BuyerId == uid ? c.SellerId : c.BuyerId, Direct = c.DeviceListingId == null })
            .FirstOrDefaultAsync(ct);
        if (peer == null || peer.Peer == uid) return;
        if (active && await db.IsBlocked(uid,peer.Peer)) return;
        if (active && peer.Direct) {
            var (a,b) = NexoraFriendship.Pair(uid,peer.Peer);
            if (!await db.NexoraFriendships.AnyAsync(f => f.UserAId == a && f.UserBId == b && f.Accepted, ct)) return;
            if (!await db.Users.AnyAsync(u => u.Id == peer.Peer && !u.IsSuspended && (u.SuspendedUntil == null || u.SuspendedUntil <= now), ct)) return;
        }
        if (active && !await db.Users.AsNoTracking().AnyAsync(u => u.Id == uid && !u.IsSuspended &&
            (u.SuspendedUntil == null || u.SuspendedUntil <= now), ct)) return;

        if (!Context.Items.TryGetValue("typing.source", out var source))
            Context.Items["typing.source"] = source = Guid.NewGuid().ToString("N");
        if (active) Context.Items["typing.active"] = conversationId;
        else Context.Items.Remove("typing.active");
        // Only the counterpart's authenticated connections receive the event.
        await Clients.User(peer.Peer).SendAsync("ConnectTyping", conversationId, (string)source!, active, ct);
    }
}
