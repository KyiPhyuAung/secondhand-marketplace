using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Data;
using Marketplace.Web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;

        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddSingleton<Marketplace.Web.Services.NexoraPushQueue>();
builder.Services.AddHostedService<Marketplace.Web.Services.NexoraPushWorker>();

builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseAuthentication();

// Listing images must obey the same audience rule, including old direct URLs.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    if (path == "/" || context.Request.Path.StartsWithSegments("/Home", StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments("/DeviceListings", StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments("/People", StringComparison.OrdinalIgnoreCase))
        context.Response.OnStarting(() => { context.Response.Headers.CacheControl = "private, no-store"; return Task.CompletedTask; });
    // Reject Windows directory aliases (trailing dots/spaces or backslashes) before static file serving.
    var firstSegment = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.TrimEnd(' ', '.');
    var uploadPath = context.Request.Path.StartsWithSegments("/uploads", StringComparison.OrdinalIgnoreCase);
    if (string.Equals(firstSegment, "uploads", StringComparison.OrdinalIgnoreCase) && !uploadPath)
    { context.Response.StatusCode = 404; return; }
    if (uploadPath)
    {
        context.Response.OnStarting(() => { context.Response.Headers.CacheControl = "private, no-store"; return Task.CompletedTask; });
        var db = context.RequestServices.GetRequiredService<ApplicationDbContext>();
        var uid = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var normalized = path.ToLowerInvariant();
        var visible = db.VisibleListings(uid);
        if (!await db.ListingPhotos.AnyAsync(p => p.FilePath.ToLower() == normalized && visible.Any(d => d.Id == p.DeviceListingId), context.RequestAborted))
        { context.Response.StatusCode = 404; return; }
    }
    await next(context);
});
// Serve product photos uploaded after compilation, not just build-time assets.
app.UseStaticFiles();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages();
app.MapHub<Marketplace.Web.Hubs.ConnectHub>("/hubs/connect", options => { options.CloseOnAuthenticationExpiration = true; });

// Seed Identity roles and the initial SuperAdmin account.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(
        scope.ServiceProvider,
        builder.Configuration);
}

app.Run();
