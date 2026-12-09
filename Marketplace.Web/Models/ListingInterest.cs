namespace Marketplace.Web.Models;
public class ListingInterest
{
    public int DeviceListingId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
