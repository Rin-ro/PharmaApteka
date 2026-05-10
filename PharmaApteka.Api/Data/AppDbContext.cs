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
        public DbSet<CartItem> CartItems => Set<CartItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("users");
                e.HasKey(u => u.Id);
                e.Property(u => u.Id).HasColumnName("user_id");
                e.Property(u => u.Login).HasColumnName("login");
                e.Property(u => u.PasswordHash).HasColumnName("password_hash");
                e.Property(u => u.EmailOrPhone).HasColumnName("email_or_phone");
                e.Property(u => u.FIO).HasColumnName("full_name");
                e.Property(u => u.DateOfCreate).HasColumnName("created_date");
            });

            modelBuilder.Entity<Category>(e =>
            {
                e.ToTable("categories");
                e.HasKey(c => c.Id);
                e.Property(c => c.Id).HasColumnName("category_id");
                e.Property(c => c.Name).HasColumnName("name");
            });

            modelBuilder.Entity<Medicine>(e =>
            {
                e.ToTable("medicines");
                e.HasKey(m => m.Id);
                e.Property(m => m.Id).HasColumnName("medicine_id");
                e.Property(m => m.CategoryId).HasColumnName("category_id");
                e.Property(m => m.Name).HasColumnName("name");
                e.Property(m => m.Description).HasColumnName("description");
                e.Property(m => m.Fabricator).HasColumnName("manufacturer");
                e.Property(m => m.Price).HasColumnName("price");
                e.Property(m => m.ExpirationDate).HasColumnName("expiration_date");
                e.Property(m => m.FormOfRelease).HasColumnName("form");
                e.Property(m => m.TheRestOfTheLayout).HasColumnName("stock_quantity");
                e.Property(m => m.Prescription).HasColumnName("prescription_required");
            });

            modelBuilder.Entity<Order>(e =>
            {
                e.ToTable("orders");
                e.HasKey(o => o.Id);
                e.Property(o => o.Id).HasColumnName("order_id");
                e.Property(o => o.UserId).HasColumnName("user_id");
                e.Property(o => o.DateOfOrder).HasColumnName("order_date");
                e.Property(o => o.Status).HasColumnName("status");
                e.Property(o => o.PaymentMethod).HasColumnName("payment_method");
                e.Property(o => o.DeliveryMethod).HasColumnName("delivery_method");
                e.Property(o => o.DateOfDelivery).HasColumnName("delivery_date");
                e.Property(o => o.Sum).HasColumnName("total_amount");
            });

            modelBuilder.Entity<OrderPosition>(e =>
            {
                e.ToTable("order_items");
                e.HasKey(op => op.Id);
                e.Property(op => op.Id).HasColumnName("item_id");
                e.Property(op => op.OrderId).HasColumnName("order_id");
                e.Property(op => op.MedicineId).HasColumnName("medicine_id");
                e.Property(op => op.Quantity).HasColumnName("quantity");
                e.Property(op => op.UnitPrice).HasColumnName("unit_price");
            });

            modelBuilder.Entity<Notification>(e =>
            {
                e.ToTable("notifications");
                e.HasKey(n => n.Id);
                e.Property(n => n.Id).HasColumnName("notification_id");
                e.Property(n => n.UserId).HasColumnName("user_id");
                e.Property(n => n.Message).HasColumnName("message");
                e.Property(n => n.CreatedDate).HasColumnName("created_date");
                e.Property(n => n.IsRead).HasColumnName("is_read");
            });

            modelBuilder.Entity<CartItem>(e =>
            {
                e.ToTable("cart_items");
                e.HasKey(ci => ci.Id);
                e.Property(ci => ci.Id).HasColumnName("item_id");
                e.Property(ci => ci.UserId).HasColumnName("user_id");
                e.Property(ci => ci.MedicineId).HasColumnName("medicine_id");
                e.Property(ci => ci.Quantity).HasColumnName("quantity");
                e.Property(ci => ci.AddedDate).HasColumnName("added_date");
            });
        }
    }
}