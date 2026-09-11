using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Models;

namespace Marketplace.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<DeviceListing> DeviceListings { get; set; }

    public DbSet<ListingSpecification> ListingSpecifications { get; set; }

    public DbSet<ListingPhoto> ListingPhotos { get; set; }
}