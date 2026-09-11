namespace Marketplace.Web.Models;

public class ListingPhoto
{
    public int Id { get; set; }

    public int DeviceListingId { get; set; }

    // Relative path to the stored image
    // Example: /uploads/listings/12/photo-1.jpg
    public string FilePath { get; set; } = string.Empty;

    // Keeps photos in the seller's chosen order
    public int DisplayOrder { get; set; }

    // First/featured photo used for marketplace cards
    public bool IsPrimary { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public DeviceListing? DeviceListing { get; set; }
}