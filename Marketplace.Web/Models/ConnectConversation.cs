namespace Marketplace.Web.Models;

public class ConnectConversation
{
    public long Id { get; set; }
    public int? DeviceListingId { get; set; }
    public DeviceListing? Listing { get; set; }
    public string BuyerId { get; set; } = "";
    public ApplicationUser Buyer { get; set; } = null!;
    public string SellerId { get; set; } = "";
    public ApplicationUser Seller { get; set; } = null!;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public long Revision { get; set; }
    public long BuyerClearedThrough { get; set; }
    public long SellerClearedThrough { get; set; }
    public bool BuyerHidden { get; set; }
    public bool SellerHidden { get; set; }
    public bool BuyerMuted { get; set; }
    public bool SellerMuted { get; set; }
}

public class ConnectMessage
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public ConnectConversation Conversation { get; set; } = null!;
    public string SenderId { get; set; } = "";
    public string Kind { get; set; } = "Text";
    public string Body { get; set; } = "";
    public decimal? Amount { get; set; }
    public string? OfferState { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
    public byte[]? PhotoBytes { get; set; }
    public string? PhotoContentType { get; set; }
    public DateTime? UnsentAt { get; set; }
}
