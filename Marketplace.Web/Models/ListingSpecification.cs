namespace Marketplace.Web.Models;

public class ListingSpecification
{
    public int Id { get; set; }

    public int DeviceListingId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DeviceListing? DeviceListing { get; set; }
}