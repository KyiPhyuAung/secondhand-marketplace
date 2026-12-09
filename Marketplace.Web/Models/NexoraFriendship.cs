namespace Marketplace.Web.Models;

public sealed class NexoraFriendship
{
    public string UserAId { get; set; } = "";
    public string UserBId { get; set; } = "";
    public string RequestedById { get; set; } = "";
    public bool Accepted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAt { get; set; }
    public ApplicationUser UserA { get; set; } = null!;
    public ApplicationUser UserB { get; set; } = null!;
    public static (string A, string B) Pair(string a, string b) => string.CompareOrdinal(a,b) < 0 ? (a,b) : (b,a);
}
