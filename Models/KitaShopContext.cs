using KitaShop.Models;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Data
{
    public class KitaShopContext : DbContext
    {
        public KitaShopContext(DbContextOptions<KitaShopContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductImage> ProductImages => Set<ProductImage>();
        public DbSet<ProductColor> ProductColors => Set<ProductColor>();
        public DbSet<ProductWeight> ProductWeights => Set<ProductWeight>();
        public DbSet<ProductDimension> ProductDimensions => Set<ProductDimension>();

        public DbSet<User> Users => Set<User>();
        public DbSet<Voucher> Vouchers => Set<Voucher>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<News> News => Set<News>();
        public DbSet<Contact> Contacts => Set<Contact>();
        public DbSet<Setting> Settings => Set<Setting>();
        public DbSet<UserVoucher> UserVouchers => Set<UserVoucher>();
        public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
        public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
        public DbSet<Cart> Carts => Set<Cart>();
        public DbSet<CartItem> CartItems => Set<CartItem>();
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<ReturnRequest> ReturnRequests { get; set; }
        public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<ProductApplication> ProductApplications => Set<ProductApplication>();
public DbSet<ProductApplicationProduct> ProductApplicationProducts => Set<ProductApplicationProduct>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Category>().ToTable("Categories");
            modelBuilder.Entity<Product>().ToTable("Products");
            modelBuilder.Entity<ProductImage>().ToTable("ProductImages");
            modelBuilder.Entity<ProductColor>().ToTable("ProductColors");
            modelBuilder.Entity<ProductSize>().ToTable("ProductSizes"); // giữ tạm
            modelBuilder.Entity<ProductWeight>().ToTable("ProductWeights");
            modelBuilder.Entity<ProductDimension>().ToTable("ProductDimensions");

            modelBuilder.Entity<User>().ToTable("Users");
            modelBuilder.Entity<Voucher>().ToTable("Vouchers");
            modelBuilder.Entity<Order>().ToTable("Orders");
            modelBuilder.Entity<OrderDetail>().ToTable("OrderDetails");
            modelBuilder.Entity<Review>().ToTable("Reviews");
            modelBuilder.Entity<News>().ToTable("News");
            modelBuilder.Entity<Contact>().ToTable("Contacts");
            modelBuilder.Entity<Setting>().ToTable("Settings");
            modelBuilder.Entity<UserVoucher>().ToTable("UserVouchers");
            modelBuilder.Entity<SupportTicket>().ToTable("SupportTickets");
            modelBuilder.Entity<SupportMessage>().ToTable("SupportMessages");
            modelBuilder.Entity<NewsletterSubscriber>().ToTable("NewsletterSubscribers");
            modelBuilder.Entity<Notification>().ToTable("Notifications");

            modelBuilder.Entity<OrderDetail>()
                .Property(x => x.LineTotal)
                .HasComputedColumnSql("[Price] * [Quantity]", stored: true);

            modelBuilder.Entity<SupportTicket>(entity =>
            {
                entity.Property(x => x.Code).HasMaxLength(20);
                entity.Property(x => x.FullName).HasMaxLength(100);
                entity.Property(x => x.Email).HasMaxLength(150);
                entity.Property(x => x.Phone).HasMaxLength(20);
                entity.Property(x => x.Subject).HasMaxLength(200);
                entity.Property(x => x.Status).HasMaxLength(30);
                entity.Property(x => x.Priority).HasMaxLength(20);

                entity.HasIndex(x => x.Code).IsUnique();
            });

            modelBuilder.Entity<SupportMessage>(entity =>
            {
                entity.Property(x => x.SenderType).HasMaxLength(20);
                entity.Property(x => x.Message).HasMaxLength(2000);

                entity.HasOne(x => x.Ticket)
                    .WithMany(x => x.Messages)
                    .HasForeignKey(x => x.TicketId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<ProductVariant>(entity =>
{
    entity.ToTable("ProductVariants");

    entity.Property(x => x.ColorName)
        .HasMaxLength(100);

    entity.Property(x => x.WeightName)
        .HasMaxLength(100);

    entity.Property(x => x.DimensionName)
        .HasMaxLength(100);

    entity.HasOne(x => x.Product)
        .WithMany(x => x.ProductVariants)
        .HasForeignKey(x => x.ProductId)
        .OnDelete(DeleteBehavior.Cascade);
});

modelBuilder.Entity<OrderDetail>()
    .HasOne(x => x.ProductVariant)
    .WithMany(x => x.OrderDetails)
    .HasForeignKey(x => x.ProductVariantId)
    .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.Property(x => x.Title).HasMaxLength(200);
                entity.Property(x => x.Message).HasMaxLength(1000);
                entity.Property(x => x.Link).HasMaxLength(300);
                entity.Property(x => x.Type).HasMaxLength(50);

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProductColor>(entity =>
            {
                entity.HasOne(x => x.Product)
                    .WithMany(x => x.ProductColors)
                    .HasForeignKey(x => x.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProductWeight>(entity =>
            {
                entity.Property(x => x.WeightValue).HasMaxLength(50).IsRequired();

                entity.HasOne(x => x.Product)
                    .WithMany(x => x.ProductWeights)
                    .HasForeignKey(x => x.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProductDimension>(entity =>
            {
                entity.Property(x => x.DimensionValue).HasMaxLength(50).IsRequired();

                entity.HasOne(x => x.Product)
                    .WithMany(x => x.ProductDimensions)
                    .HasForeignKey(x => x.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<Cart>().ToTable("Carts");
modelBuilder.Entity<CartItem>().ToTable("CartItems");

modelBuilder.Entity<CartItem>(entity =>
{
    entity.HasOne(x => x.Cart)
        .WithMany(x => x.CartItems)
        .HasForeignKey(x => x.CartId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne(x => x.Product)
        .WithMany()
        .HasForeignKey(x => x.ProductId)
        .OnDelete(DeleteBehavior.Cascade);
});
modelBuilder.Entity<ProductApplication>().ToTable("ProductApplications");
modelBuilder.Entity<ProductApplicationProduct>().ToTable("ProductApplicationProducts");

modelBuilder.Entity<ProductApplication>(entity =>
{
    entity.HasIndex(x => x.Slug).IsUnique();

    entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
    entity.Property(x => x.Slug).HasMaxLength(150).IsRequired();
    entity.Property(x => x.Description).HasMaxLength(500);
});

modelBuilder.Entity<ProductApplicationProduct>(entity =>
{
    entity.HasOne(x => x.Product)
        .WithMany()
        .HasForeignKey(x => x.ProductId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne(x => x.Application)
        .WithMany(x => x.ProductApplicationProducts)
        .HasForeignKey(x => x.ApplicationId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasIndex(x => new { x.ProductId, x.ApplicationId }).IsUnique();
});
        }
    }
}