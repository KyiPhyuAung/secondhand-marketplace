namespace Marketplace.Web.Models;

// Unmapped projection for the aggregated PostgreSQL query.
public sealed class InterestNotificationRow
{
    public int ListingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Other { get; set; }
    public int Count { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public long UnreadGroups { get; set; }
}
