namespace Marketplace.Web.Models;
public sealed record MemberCard(string Id, string Name, DateTime Joined, bool EmailVerified, bool Restricted);
public sealed record MemberListing(int Id, string Title, string Category, string Condition, decimal Price, string? Photo);
public sealed record MemberProfile(MemberCard Member, string Relationship, bool Own, int ActiveCount, int SoldCount, IReadOnlyList<MemberListing> Listings, int Page, bool ShowProfileDetails, bool AllowRequests);
public sealed record PeoplePage(string Search, int Page, bool More, IReadOnlyList<MemberCard> Members, IReadOnlyList<MemberCard> Incoming, IReadOnlyList<MemberCard> Outgoing, IReadOnlyList<MemberCard> Friends);
