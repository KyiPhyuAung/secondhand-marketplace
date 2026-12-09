using System.Security.Claims;
using Marketplace.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProfileController> _logger;
    private const int MaxPhotoBytes = 3 * 1024 * 1024;
    public ProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
        IWebHostEnvironment env, ILogger<ProfileController> logger)
    { _users = users; _signIn = signIn; _env = env; _logger = logger; }

    private string AvatarDirectory => Path.Combine(_env.ContentRootPath, "App_Data", "profile-avatars");
    private IActionResult ErrorMessage(string message) { TempData["ProfileError"] = message; return RedirectToAction(nameof(Index)); }
    private IActionResult SuccessMessage(string message) { TempData["ProfileSuccess"] = message; return RedirectToAction(nameof(Index)); }
    private static string Errors(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Description));
    private async Task<IdentityResult> SetClaim(ApplicationUser user, string type, string value)
    {
        var previous = (await _users.GetClaimsAsync(user)).FirstOrDefault(c => c.Type == type);
        if (previous?.Value == value) return IdentityResult.Success;
        var claim = new Claim(type, value);
        return previous is null ? await _users.AddClaimAsync(user, claim) : await _users.ReplaceClaimAsync(user, previous, claim);
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var claims = await _users.GetClaimsAsync(user);
        var avatar = claims.FirstOrDefault(c => c.Type == StudioPersonalization.AvatarClaim)?.Value;
        var palette = StudioPersonalization.Normalize(claims.FirstOrDefault(c => c.Type == StudioPersonalization.PaletteClaim)?.Value);
        return View(new StudioProfileView(user.DisplayName ?? "", user.Email ?? "", palette,
            StudioPersonalization.IsAvatar(avatar) && System.IO.File.Exists(Path.Combine(AvatarDirectory, avatar!)),
            await _users.HasPasswordAsync(user)));
    }
    [HttpPost]
    public async Task<IActionResult> UpdateName([FromForm] string? displayName)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        displayName = displayName?.Trim();
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 80 || displayName.Any(char.IsControl))
            return ErrorMessage("Enter a display name of 1–80 characters.");
        user.DisplayName = displayName;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded) return ErrorMessage(Errors(result));
        return SuccessMessage("Display name updated.");
    }
    [HttpPost]
    public async Task<IActionResult> UpdatePalette([FromForm] string? palette)
    {
        var ajax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        var user = await _users.GetUserAsync(User);
        if (user is null) return ajax ? Unauthorized() : Challenge();
        if (!StudioPersonalization.IsPalette(palette))
            return ajax ? BadRequest(new { error = "Invalid palette." }) : ErrorMessage("Choose a theme from the collection.");
        var result = await SetClaim(user, StudioPersonalization.PaletteClaim, palette!);
        if (!result.Succeeded)
            return ajax ? Conflict(new { error = Errors(result) }) : ErrorMessage(Errors(result));
        await _signIn.RefreshSignInAsync(user);
        return ajax ? Json(new { palette }) : SuccessMessage("Your theme is saved to your account.");
    }
    [HttpPost]
    public async Task<IActionResult> ChangePassword([FromForm] string? currentPassword, [FromForm] string? newPassword, [FromForm] string? confirmPassword)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword) || newPassword.Length > 256 || currentPassword.Length > 256)
            return ErrorMessage("Enter your current password and a new password (up to 256 characters).");
        if (newPassword != confirmPassword) return ErrorMessage("The new passwords do not match.");
        if (newPassword == currentPassword) return ErrorMessage("Choose a different password.");
        var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded) return ErrorMessage(Errors(result));
        await _signIn.RefreshSignInAsync(user);
        return SuccessMessage("Password changed successfully.");
    }
    [HttpPost]
    [RequestSizeLimit(4 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 4 * 1024 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (avatar is null || avatar.Length < 12 || avatar.Length > MaxPhotoBytes)
            return ErrorMessage("Select a JPG, PNG or WebP image up to 3 MB.");
        using var buffer = new MemoryStream();
        await avatar.CopyToAsync(buffer);
        if (buffer.Length > MaxPhotoBytes) return ErrorMessage("The image is too large.");
        var bytes = buffer.ToArray();
        var extension = ImageExtension(bytes);
        if (extension is null) return ErrorMessage("Unsupported image. Select a JPG, PNG or WebP file.");
        var key = Guid.NewGuid().ToString("N") + extension;
        var previous = (await _users.GetClaimsAsync(user)).FirstOrDefault(c => c.Type == StudioPersonalization.AvatarClaim)?.Value;
        var path = Path.Combine(AvatarDirectory, key);
        try
        {
            Directory.CreateDirectory(AvatarDirectory);
            var ignore = Path.Combine(AvatarDirectory, ".gitignore");
            if (!System.IO.File.Exists(ignore)) await System.IO.File.WriteAllTextAsync(ignore, "*\n!.gitignore\n");
            await System.IO.File.WriteAllBytesAsync(path, bytes);
        }
        catch (IOException ex) { _logger.LogWarning(ex, "Avatar storage failed"); return ErrorMessage("Photo could not be stored."); }
        catch (UnauthorizedAccessException ex) { _logger.LogWarning(ex, "Avatar storage denied"); return ErrorMessage("Photo storage is unavailable."); }
        var result = await SetClaim(user, StudioPersonalization.AvatarClaim, key);
        if (!result.Succeeded) { DeleteAvatar(key); return ErrorMessage(Errors(result)); }
        await _signIn.RefreshSignInAsync(user);
        DeleteAvatar(previous);
        return SuccessMessage("Profile photo updated.");
    }
    [HttpPost]
    public async Task<IActionResult> RemoveAvatar()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var claims = (await _users.GetClaimsAsync(user)).Where(c => c.Type == StudioPersonalization.AvatarClaim).ToList();
        if (claims.Count > 0)
        {
            var result = await _users.RemoveClaimsAsync(user, claims);
            if (!result.Succeeded) return ErrorMessage(Errors(result));
            await _signIn.RefreshSignInAsync(user);
            foreach (var claim in claims) DeleteAvatar(claim.Value);
        }
        return SuccessMessage("Profile photo removed.");
    }
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Avatar()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var key = (await _users.GetClaimsAsync(user)).FirstOrDefault(c => c.Type == StudioPersonalization.AvatarClaim)?.Value;
        if (!StudioPersonalization.IsAvatar(key)) return NotFound();
        var path = Path.Combine(AvatarDirectory, key!);
        if (!System.IO.File.Exists(path)) return NotFound();
        var mime = Path.GetExtension(key!) switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, mime);
    }
    private void DeleteAvatar(string? key)
    {
        if (!StudioPersonalization.IsAvatar(key)) return;
        try { System.IO.File.Delete(Path.Combine(AvatarDirectory, key!)); }
        catch (IOException ex) { _logger.LogWarning(ex, "Old avatar cleanup failed"); }
        catch (UnauthorizedAccessException ex) { _logger.LogWarning(ex, "Old avatar cleanup denied"); }
    }
    // Raster signature checks; not a full image decoder. No SVG or original file names are accepted.
    private static string? ImageExtension(byte[] b)
    {
        if (b.Length < 12) return null;
        if (b.AsSpan(0, 8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})) return ".png";
        if (b[0] == 255 && b[1] == 216 && b[2] == 255 && b[^2] == 255 && b[^1] == 217) return ".jpg";
        if (b.AsSpan(0,4).SequenceEqual("RIFF"u8) && b.AsSpan(8,4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
