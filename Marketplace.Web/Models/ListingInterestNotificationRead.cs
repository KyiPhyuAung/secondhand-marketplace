namespace Marketplace.Web.Models;

// Read watermark per seller and listing; interest rows remain the source of truth.
public sealed class ListingInterestNotificationRead
{
    public int DeviceListingId { get; set; }
    public string SellerId { get; set; } = string.Empty;
    public DateTime ReadThrough { get; set; }
}
