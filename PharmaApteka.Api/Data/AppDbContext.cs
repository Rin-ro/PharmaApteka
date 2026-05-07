using Microsoft.EntityFrameworkCore;
using AptekaLib;

namespace PharmaApteka.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Medicine> Medicines => Set<Medicine>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderPosition> OrderPositions => Set<OrderPosition>();
        public DbSet<Notification> Notifications => Set<Notification>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().ToTable("users");
            modelBuilder.Entity<Category>().ToTable("categories");
            modelBuilder.Entity<Medicine>().ToTable("medicines");
            modelBuilder.Entity<Order>().ToTable("orders");
            modelBuilder.Entity<OrderPosition>().ToTable("order_items");
            modelBuilder.Entity<Notification>().ToTable("notifications");

            modelBuilder.Entity<User>().HasKey(u => u.Id);
            modelBuilder.Entity<Category>().HasKey(c => c.Id);
            modelBuilder.Entity<Medicine>().HasKey(m => m.Id);
            modelBuilder.Entity<Order>().HasKey(o => o.Id);
            modelBuilder.Entity<OrderPosition>().HasKey(op => op.Id);
            modelBuilder.Entity<Notification>().HasKey(n => n.Id);

            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(u => u.Id).HasColumnName("user_id");
                entity.Property(u => u.Login).HasColumnName("login");
                entity.Property(u => u.PasswordHash).HasColumnName("password_hash");
                entity.Property(u => u.EmailOrPhone).HasColumnName("email_or_phone");
                entity.Property(u => u.FIO).HasColumnName("full_name");
                entity.Property(u => u.DateOfCreate).HasColumnName("created_date");
            });

            modelBuilder.Entity<Medicine>(entity =>
            {
                entity.Property(m => m.Id).HasColumnName("medicine_id");
                entity.Property(m => m.CategoryId).HasColumnName("category_id");
                entity.Property(m => m.Name).HasColumnName("name");
                entity.Property(m => m.Description).HasColumnName("description");
                entity.Property(m => m.Fabricator).HasColumnName("manufacturer");
                entity.Property(m => m.Price).HasColumnName("price");
                entity.Property(m => m.ExpirationDate).HasColumnName("expiration_date");
                entity.Property(m => m.FormOfRelease).HasColumnName("form");
                entity.Property(m => m.TheRestOfTheLayout).HasColumnName("stock_quantity");
                entity.Property(m => m.Prescription).HasColumnName("prescription_required");
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(o => o.Id).HasColumnName("order_id");
                entity.Property(o => o.UserId).HasColumnName("user_id");
                entity.Property(o => o.DateOfOrder).HasColumnName("order_date");
                entity.Property(o => o.Status).HasColumnName("status");
                entity.Property(o => o.PaymentMethod).HasColumnName("payment_method");
                entity.Property(o => o.DeliveryMethod).HasColumnName("delivery_method");
                entity.Property(o => o.Sum).HasColumnName("total_amount");
                entity.HasMany<OrderPosition>()
                      .WithOne()
                      .HasForeignKey(op => op.OrderId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<OrderPosition>(entity =>
            {
                entity.Property(op => op.Id).HasColumnName("item_id");
                entity.Property(op => op.OrderId).HasColumnName("order_id");
                entity.Property(op => op.MedicineId).HasColumnName("medicine_id");
                entity.Property(op => op.Quantity).HasColumnName("quantity");
                entity.Property(op => op.UnitPrice).HasColumnName("unit_price");
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.Property(n => n.Id).HasColumnName("notification_id");
                entity.Property(n => n.UserId).HasColumnName("user_id");
                entity.Property(n => n.Message).HasColumnName("message");
                entity.Property(n => n.CreatedDate).HasColumnName("created_date");
                entity.Property(n => n.IsRead).HasColumnName("is_read");
            });
        }
    }
}