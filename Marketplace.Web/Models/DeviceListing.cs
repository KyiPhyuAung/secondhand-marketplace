namespace Marketplace.Web.Models;

public class DeviceListing
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal ExpectedPrice { get; set; }

    public string Condition { get; set; } = string.Empty;

    public string Status { get; set; } = "Available";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ListingSpecification> Specifications { get; set; } = new();

    public List<ListingPhoto> Photos { get; set; } = new();
}