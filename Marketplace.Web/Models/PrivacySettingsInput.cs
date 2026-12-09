using System.ComponentModel.DataAnnotations;
namespace Marketplace.Web.Models;
public sealed class PrivacySettingsInput
{
    [Range(0,2)] public int ProfileAudience { get; set; }
    [Range(0,2)] public int DefaultListingAudience { get; set; }
    public bool HideFromPeople { get; set; }
    public bool DisableFriendRequests { get; set; }
    public bool ShareConnectEmail { get; set; }
    public bool MuteMessagePopups { get; set; }
    public bool MuteInterestPopups { get; set; }
}
