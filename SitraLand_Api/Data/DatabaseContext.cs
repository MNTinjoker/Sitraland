using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Configurations.Entities;

namespace SitraLand_Api.Data
{
    public class DatabaseContext : IdentityDbContext<ApiUser>
    {
        public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
        { }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Basket> Baskets { get; set; }
        public DbSet<BasketItem> BasketItems { get; set; }
        public DbSet<ProductGallery> ProductGallerys { get; set; }
        public DbSet<SiteSetting> SiteSettings { get; set; }
        public DbSet<CustomProductCollection> CustomProductCollections { get; set; }
        public DbSet<CustomProductCollectionItem> CustomProductCollectionItems { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfiguration(new RoleConfiguration());

            builder.Entity<ApiUser>(entity =>
            {
                entity.Property(user => user.FullName).HasMaxLength(100);
            });

            builder.Entity<Basket>(entity =>
            {
                // National codes are identifiers, not numbers. Keep the column wide enough
                // to preserve legacy numeric values while accepting leading-zero 10-digit codes.
                entity.Property(basket => basket.NationalCode).HasMaxLength(20);
                entity.Property(basket => basket.UserId).HasMaxLength(450);
                entity.HasIndex(basket => basket.UserId);
                entity.HasOne<ApiUser>().WithMany().HasForeignKey(basket => basket.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(basket => basket.RequestId).HasColumnType("uniqueidentifier");
                entity.HasIndex(basket => basket.RequestId)
                    .IsUnique()
                    .HasFilter("[RequestId] IS NOT NULL");
            });

            builder.Entity<BasketItem>(entity =>
            {
                entity.HasKey(item => item.BasketItemId);
                entity.HasIndex(item => new { item.BasketId, item.ProductId }).IsUnique();
                entity.HasOne<Basket>().WithMany(basket => basket.Items)
                    .HasForeignKey(item => item.BasketId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ProductGallery>(entity =>
            {
                entity.HasIndex(g => g.ProductId);
            });

            // The category list and the "only available products" filter are the
            // most used queries of the shop, they need an index.
            builder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => p.CategoryId);
                entity.HasIndex(p => p.IsActive);
            });

            builder.Entity<CustomProductCollection>(entity =>
            {
                entity.HasKey(x => x.CollectionId);
                entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
                entity.Property(x => x.Subtitle).HasMaxLength(300);
                entity.Property(x => x.DisplayMode).HasMaxLength(20).IsRequired();
                entity.HasIndex(x => new { x.IsActive, x.SortOrder });
            });
            builder.Entity<CustomProductCollectionItem>(entity =>
            {
                entity.HasKey(x => new { x.CollectionId, x.ProductId });
                entity.HasIndex(x => new { x.ProductId, x.CollectionId });
                entity.HasOne(x => x.Collection).WithMany(x => x.Items).HasForeignKey(x => x.CollectionId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<SiteSetting>(entity =>
            {
                entity.HasIndex(s => s.Key).IsUnique();
                entity.Property(s => s.Key).IsRequired();
            });
        }
    }
}
