using Marketplace.Web.Models;
namespace Marketplace.Web.Data;
public static class ListingAudienceExtensions
{
    public static IQueryable<DeviceListing> VisibleListings(this ApplicationDbContext db, string? viewer)
    {
        if (string.IsNullOrWhiteSpace(viewer)) return db.DeviceListings.Where(d => d.Audience == 0);
        return db.DeviceListings.Where(d => d.Audience == 0 || d.SellerId == viewer ||
            (d.Audience == 1 && d.SellerId != null && db.NexoraFriendships.Any(f => f.Accepted &&
                ((f.UserAId == viewer && f.UserBId == d.SellerId) || (f.UserBId == viewer && f.UserAId == d.SellerId)))));
    }
}
