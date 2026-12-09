using Microsoft.AspNetCore.Identity;

namespace Marketplace.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public bool ShareConnectEmail { get; set; }
    // Zero/false defaults preserve existing accounts and listings.
    public int ProfileAudience { get; set; }
    public int DefaultListingAudience { get; set; }
    public bool HideFromPeople { get; set; }
    public bool DisableFriendRequests { get; set; }
    public bool MuteMessagePopups { get; set; }
    public bool MuteInterestPopups { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsSuspended { get; set; } = false;

    public DateTime? SuspendedUntil { get; set; }

    public List<DeviceListing> Listings { get; set; } = new();
}