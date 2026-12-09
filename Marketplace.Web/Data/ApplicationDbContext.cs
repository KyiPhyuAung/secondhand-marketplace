using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Marketplace.Web.Models;

namespace Marketplace.Web.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<DeviceListing> DeviceListings { get; set; }

    public DbSet<ListingSpecification> ListingSpecifications { get; set; }

    public DbSet<ListingPhoto> ListingPhotos { get; set; }
    public DbSet<ListingInterest> ListingInterests { get; set; }

    public DbSet<ConnectConversation> ConnectConversations { get; set; }
    public DbSet<ConnectMessage> ConnectMessages { get; set; }

    public DbSet<NexoraFriendship> NexoraFriendships { get; set; }

    public DbSet<ListingInterestNotificationRead> ListingInterestNotificationReads { get; set; }

    public DbSet<NexoraPushDevice> NexoraPushDevices { get; set; }
    public DbSet<NexoraBlock> NexoraBlocks { get; set; }
    public DbSet<NexoraReport> NexoraReports { get; set; }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<NexoraPushDevice>(e=>{
            e.HasKey(x=>x.Endpoint); e.Property(x=>x.Endpoint).HasMaxLength(2048);
            e.Property(x=>x.DeviceId).HasMaxLength(64);e.Property(x=>x.P256dh).HasMaxLength(128);e.Property(x=>x.Auth).HasMaxLength(64);
            e.HasIndex(x=>new{x.UserId,x.DeviceId});
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<NexoraBlock>(e => {
            e.HasKey(x => new { x.BlockerId, x.BlockedId });
            e.HasIndex(x => x.BlockedId);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.BlockerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.BlockedId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<NexoraReport>(e => {
            e.Property(x => x.Reason).HasMaxLength(40);
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasIndex(x => new { x.ReporterId, x.ReportedId, x.CreatedAt });
        });
        builder.Entity<NexoraFriendship>(e => {
            e.HasKey(x => new { x.UserAId, x.UserBId });
            e.HasIndex(x => x.UserBId);
            e.HasOne(x => x.UserA).WithMany().HasForeignKey(x => x.UserAId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.UserB).WithMany().HasForeignKey(x => x.UserBId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Accepted).IsConcurrencyToken();
        });
        builder.Entity<ConnectConversation>(e => {
            e.HasIndex(x => new { x.DeviceListingId, x.BuyerId }).IsUnique();
            e.HasIndex(x => new { x.BuyerId, x.SellerId }).IsUnique().HasFilter("\"DeviceListingId\" IS NULL");
            e.HasIndex(x => new { x.SellerId, x.UpdatedAt });
            e.HasIndex(x => new { x.BuyerId, x.UpdatedAt });
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.DeviceListingId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ConnectMessage>(e => {
            e.HasIndex(x => new { x.ConversationId, x.Id });
            e.Property(x => x.Body).HasMaxLength(2000);
            e.Property(x => x.PhotoContentType).HasMaxLength(32);
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.OfferState).HasMaxLength(16);
            e.Property(x => x.Amount).HasPrecision(18, 0);
            e.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ListingInterestNotificationRead>(e => {
            e.HasKey(x => new { x.DeviceListingId, x.SellerId });
            e.HasOne<DeviceListing>().WithMany().HasForeignKey(x => x.DeviceListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<ListingInterest>(e => {
            e.HasKey(x => new { x.DeviceListingId, x.UserId });
            e.HasOne<DeviceListing>().WithMany().HasForeignKey(x => x.DeviceListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}