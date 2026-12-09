namespace Marketplace.Web.Models;
public sealed class NexoraPushDevice
{
    public string Endpoint { get; set; } = "";
    public string UserId { get; set; } = "";
    public string DeviceId { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
