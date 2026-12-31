using Microsoft.EntityFrameworkCore;
using Elephanta.Domain.Entities;
using Elephanta.Infrastructure.Persistence.Configurations;
using Elephanta.Domain.Common;

namespace Elephanta.Infrastructure.Persistence;

// Create a migration
// dotnet ef migrations add InitialCreate --project Elephanta.Infrastructure --startup-project Elephanta.API

// Update the database
// dotnet ef database update --project Elephanta.Infrastructure --startup-project Elephanta.API

public class ElephantaDbContext : DbContext
{
    public ElephantaDbContext(DbContextOptions<ElephantaDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<Role> Roles { get; set; } = null!;

    public DbSet<UserRole> UserRoles { get; set; } = null!;

    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

    public DbSet<UserAddress> UserAddresses { get; set; } = null!;

    public DbSet<Category> Categories { get; set; } = null!;

    public DbSet<Product> Products { get; set; } = null!;

    public DbSet<ProductImage> ProductImages { get; set; } = null!;

    public DbSet<Media> Medias { get; set; } = null!;

    public DbSet<ProductReview> ProductReviews { get; set; } = null!;
    public DbSet<ProductReviewImage> ProductReviewImages { get; set; } = null!;
    public DbSet<ProductFaq> ProductFaqs { get; set; } = null!;
    public DbSet<CommonFaq> CommonFaqs { get; set; } = null!;
    public DbSet<CustomerSupportRequest> CustomerSupportRequests { get; set; } = null!;

    public DbSet<Offer> Offers { get; set; } = null!;
    public DbSet<OfferImage> OfferImages { get; set; } = null!;
    public DbSet<OfferUsage> OfferUsages { get; set; } = null!;
    public DbSet<Cart> Carts { get; set; } = null!;
    public DbSet<CartItem> CartItems { get; set; } = null!;
    public DbSet<Wishlist> Wishlists { get; set; } = null!;
    public DbSet<Order> Orders { get; set; } = null!;
    public DbSet<OrderItem> OrderItems { get; set; } = null!;
    public DbSet<OrderAddress> OrderAddresses { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<PaymentRefund> PaymentRefunds { get; set; } = null!;
    public DbSet<OrderShipment> OrderShipments { get; set; } = null!;
    public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; } = null!;

    public DbSet<ReturnShipment> ReturnShipments { get; set; } = null!;

    public DbSet<ReturnStatusHistory> ReturnStatusHistories { get; set; } = null!;

    public DbSet<ReturnRequest> ReturnRequests { get; set; } = null!;
    public DbSet<ReturnRequestItem> ReturnRequestItems { get; set; } = null!;

    public DbSet<WebsiteSetting> WebsiteSettings { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new RoleConfiguration());
        modelBuilder.ApplyConfiguration(new UserRoleConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new CartItemConfiguration());
        modelBuilder.ApplyConfiguration(new CartConfiguration());
        modelBuilder.ApplyConfiguration(new WishlistConfiguration());
        modelBuilder.ApplyConfiguration(new OfferConfiguration());
        modelBuilder.ApplyConfiguration(new OfferImageConfiguration());
        modelBuilder.ApplyConfiguration(new OfferUsageConfiguration());
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
        modelBuilder.ApplyConfiguration(new OrderItemConfiguration());
        modelBuilder.ApplyConfiguration(new OrderAddressConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentRefundConfiguration());
        modelBuilder.ApplyConfiguration(new OrderShipmentConfiguration());
        modelBuilder.ApplyConfiguration(new OrderStatusHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new ReturnShipmentConfiguration());
        modelBuilder.ApplyConfiguration(new ReturnStatusHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new ReturnRequestConfiguration());
        modelBuilder.ApplyConfiguration(new ReturnRequestItemConfiguration());
        modelBuilder.ApplyConfiguration(new ProductImageConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
        modelBuilder.ApplyConfiguration(new ProductReviewConfiguration());
        modelBuilder.ApplyConfiguration(new ProductReviewImageConfiguration());
        modelBuilder.ApplyConfiguration(new UserAddressConfiguration());
        modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        modelBuilder.ApplyConfiguration(new MediaConfiguration());
        modelBuilder.ApplyConfiguration(new ProductFaqConfiguration());
        modelBuilder.ApplyConfiguration(new CommonFaqConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerSupportRequestConfiguration());
        modelBuilder.ApplyConfiguration(new WebsiteSettingConfiguration());
        modelBuilder.Entity<User>();
        modelBuilder.Entity<Role>();
        modelBuilder.Entity<UserRole>();
        modelBuilder.Entity<RefreshToken>();
        modelBuilder.Entity<CartItem>();
        modelBuilder.Entity<Cart>();
        modelBuilder.Entity<Wishlist>();
        modelBuilder.Entity<Offer>();
        modelBuilder.Entity<OfferImage>();
        modelBuilder.Entity<OfferUsage>();
        modelBuilder.Entity<Order>();
        modelBuilder.Entity<OrderItem>();
        modelBuilder.Entity<OrderAddress>();
        modelBuilder.Entity<Payment>();
        modelBuilder.Entity<PaymentRefund>();
        modelBuilder.Entity<OrderShipment>();
        modelBuilder.Entity<OrderStatusHistory>();
        modelBuilder.Entity<ReturnShipment>();
        modelBuilder.Entity<ReturnStatusHistory>();
        modelBuilder.Entity<ReturnRequest>();
        modelBuilder.Entity<ReturnRequestItem>();
        modelBuilder.Entity<ProductImage>();
        modelBuilder.Entity<Product>();
        modelBuilder.Entity<ProductReview>();
        modelBuilder.Entity<ProductReviewImage>();
        modelBuilder.Entity<UserAddress>();
        modelBuilder.Entity<Category>();
        modelBuilder.Entity<Media>();
        modelBuilder.Entity<ProductFaq>();
        modelBuilder.Entity<CommonFaq>();
        modelBuilder.Entity<CustomerSupportRequest>();
        modelBuilder.Entity<WebsiteSetting>();
    }

    public override int SaveChanges()
    {
        ApplyTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyTimestamps()
    {
        var utcNow = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAt == default)
                    entry.Entity.CreatedAt = utcNow;

                entry.Entity.UpdatedAt = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
            }
        }
    }
}
