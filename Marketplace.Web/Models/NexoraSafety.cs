namespace Marketplace.Web.Models;
public sealed class NexoraBlock
{
    public string BlockerId { get; set; } = "";
    public string BlockedId { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public sealed class NexoraReport
{
    public long Id { get; set; }
    public string ReporterId { get; set; } = "";
    public string ReportedId { get; set; } = "";
    public string Reason { get; set; } = "";
    public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public sealed record SafetyPage(IReadOnlyList<MemberCard> Blocked, IReadOnlyList<NexoraReport> Reports);
