namespace Marketplace.Web.Models;

public sealed record StudioPalette(string Id, string Name, string Description);

public static class StudioPersonalization
{
    public const string PaletteClaim = "marketplace:palette";
    public const string AvatarClaim = "marketplace:avatar";
    public static IReadOnlyList<StudioPalette> Palettes { get; } = Array.AsReadOnly(new StudioPalette[]
    {
        new("studio-blue", "Studio Blue", "Original electric blue"),
        new("aurora", "Aurora", "Violet / teal"),
        new("royal", "Royal Indigo", "Indigo / periwinkle"),
        new("glacier", "Glacier", "Ice blue / cyan"),
        new("titanium", "Titanium", "Graphite / silver"),
        new("rose", "Rose Quartz", "Rose / dusty pink"),
        new("sunset", "Sunset", "Coral / peach"),
        new("ember", "Ember", "Crimson / amber"),
        new("amethyst", "Amethyst", "Purple / lavender"),
        new("ocean", "Deep Ocean", "Navy / turquoise"),
        new("jade", "Jade", "Muted emerald / mint"),
        new("champagne", "Champagne", "Sand / gold"),
        new("orchid", "Orchid", "Magenta / violet"),
        new("sakura", "Sakura", "Blush / lilac"),
        new("cosmic", "Cosmic", "Blue / midnight violet")
    });
    public static bool IsPalette(string? id) => Palettes.Any(p => p.Id == id);
    public static string Normalize(string? id) => IsPalette(id) ? id! : "studio-blue";
    public static bool IsAvatar(string? key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        var extension = Path.GetExtension(key);
        return (extension is ".png" or ".jpg" or ".webp") &&
            Guid.TryParseExact(Path.GetFileNameWithoutExtension(key), "N", out _) &&
            key == Path.GetFileName(key);
    }
}

public sealed record StudioProfileView(string Name, string Email, string Palette, bool HasAvatar, bool HasPassword);
