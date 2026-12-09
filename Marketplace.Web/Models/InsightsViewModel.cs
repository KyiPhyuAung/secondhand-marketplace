namespace Marketplace.Web.Models;
public sealed record InsightsDay(DateTime Date, int Listings, int Interests, int Messages, int Offers);
public sealed record InsightsListing(int Id, string Title, string Status, int Interests, int Offers);
public sealed class InsightsViewModel
{
    public int Days { get; init; }
    public int TotalListings { get; init; }
    public int Available { get; init; }
    public int Sold { get; init; }
    public int Saved { get; init; }
    public int Interests { get; init; }
    public int Conversations { get; init; }
    public int Unread { get; init; }
    public int PendingBuyerOffers { get; init; }
    public int Agreements { get; init; }
    public List<InsightsDay> Trend { get; init; } = new();
    public List<InsightsListing> Top { get; init; } = new();
}
