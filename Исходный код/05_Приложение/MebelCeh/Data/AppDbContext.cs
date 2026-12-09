using Microsoft.EntityFrameworkCore;
using MebelCeh.Models;

namespace MebelCeh.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<MaterialMovement> MaterialMovements => Set<MaterialMovement>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    // представления
    public DbSet<OrderSummary> OrderSummaries => Set<OrderSummary>();
    public DbSet<LowStock> LowStocks => Set<LowStock>();
    public DbSet<MasterWorkload> MasterWorkloads => Set<MasterWorkload>();
    public DbSet<MonthlyRevenue> MonthlyRevenues => Set<MonthlyRevenue>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseNpgsql(DbSettings.ConnectionString);

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasColumnName("user_id").ValueGeneratedOnAdd();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(120);
            e.Property(x => x.Login).HasColumnName("login").HasMaxLength(50);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash");
            e.Property(x => x.Role).HasColumnName("role").HasMaxLength(10);
            e.Ignore(x => x.RoleName);
        });

        mb.Entity<Client>(e =>
        {
            e.ToTable("clients");
            e.HasKey(x => x.ClientId);
            e.Property(x => x.ClientId).HasColumnName("client_id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150);
            e.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(20);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(100);
            e.Property(x => x.Address).HasColumnName("address").HasMaxLength(250);
        });

        mb.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.HasKey(x => x.ProductId);
            e.Property(x => x.ProductId).HasColumnName("product_id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120);
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(60);
            e.Property(x => x.BasePrice).HasColumnName("base_price").HasPrecision(12, 2);
            e.Property(x => x.LaborHours).HasColumnName("labor_hours").HasPrecision(6, 2);
        });

        mb.Entity<Material>(e =>
        {
            e.ToTable("materials");
            e.HasKey(x => x.MaterialId);
            e.Property(x => x.MaterialId).HasColumnName("material_id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(120);
            e.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(10);
            e.Property(x => x.Price).HasColumnName("price").HasPrecision(12, 2);
            e.Property(x => x.StockQty).HasColumnName("stock_qty").HasPrecision(12, 3);
            e.Property(x => x.MinStock).HasColumnName("min_stock").HasPrecision(12, 3);
            e.Ignore(x => x.IsLow);
        });

        mb.Entity<ProductMaterial>(e =>
        {
            e.ToTable("product_materials");
            e.HasKey(x => new { x.ProductId, x.MaterialId });
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.MaterialId).HasColumnName("material_id");
            e.Property(x => x.QtyPerUnit).HasColumnName("qty_per_unit").HasPrecision(12, 3);
        });

        mb.Entity<Order>(e =>
        {
            e.ToTable("orders");
            e.HasKey(x => x.OrderId);
            e.Property(x => x.OrderId).HasColumnName("order_id").ValueGeneratedOnAdd();
            e.Property(x => x.OrderNumber).HasColumnName("order_number").HasMaxLength(20);
            e.Property(x => x.ClientId).HasColumnName("client_id");
            e.Property(x => x.MasterId).HasColumnName("master_id");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.DueDate).HasColumnName("due_date");

            e.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId);
            e.HasOne(x => x.Master).WithMany().HasForeignKey(x => x.MasterId);
        });

        mb.Entity<OrderItem>(e =>
        {
            e.ToTable("order_items");
            e.HasKey(x => x.OrderItemId);
            e.Property(x => x.OrderItemId).HasColumnName("order_item_id").ValueGeneratedOnAdd();
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(12, 2);
            e.Ignore(x => x.LineTotal);

            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        mb.Entity<Payment>(e =>
        {
            e.ToTable("payments");
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.PaymentId).HasColumnName("payment_id").ValueGeneratedOnAdd();
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.PaidAt).HasColumnName("paid_at");
            e.Property(x => x.Amount).HasColumnName("amount").HasPrecision(12, 2);
        });

        mb.Entity<MaterialMovement>(e =>
        {
            e.ToTable("material_movements");
            e.HasKey(x => x.MovementId);
            e.Property(x => x.MovementId).HasColumnName("movement_id").ValueGeneratedOnAdd();
            e.Property(x => x.MaterialId).HasColumnName("material_id");
            e.Property(x => x.MovementType).HasColumnName("movement_type").HasMaxLength(10);
            e.Property(x => x.Quantity).HasColumnName("quantity").HasPrecision(12, 3);
            e.Property(x => x.MovedAt).HasColumnName("moved_at");

            e.HasOne(x => x.Material).WithMany().HasForeignKey(x => x.MaterialId);
        });

        mb.Entity<OrderStatusHistory>(e =>
        {
            e.ToTable("order_status_history");
            e.HasKey(x => x.HistoryId);
            e.Property(x => x.HistoryId).HasColumnName("history_id").ValueGeneratedOnAdd();
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.ChangedAt).HasColumnName("changed_at");
        });

        // ---------- представления ----------
        mb.Entity<OrderSummary>(e =>
        {
            e.HasNoKey();
            e.ToView("v_order_summary");
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.OrderNumber).HasColumnName("order_number");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.ClientName).HasColumnName("client_name");
            e.Property(x => x.ClientPhone).HasColumnName("client_phone");
            e.Property(x => x.MasterName).HasColumnName("master_name");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.DueDate).HasColumnName("due_date");
            e.Property(x => x.ItemsCount).HasColumnName("items_count");
            e.Property(x => x.TotalAmount).HasColumnName("total_amount");
            e.Property(x => x.PaidAmount).HasColumnName("paid_amount");
            e.Property(x => x.Debt).HasColumnName("debt");
        });

        mb.Entity<LowStock>(e =>
        {
            e.HasNoKey();
            e.ToView("v_low_stock");
            e.Property(x => x.MaterialId).HasColumnName("material_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Unit).HasColumnName("unit");
            e.Property(x => x.StockQty).HasColumnName("stock_qty");
            e.Property(x => x.MinStock).HasColumnName("min_stock");
            e.Property(x => x.ShortageQty).HasColumnName("shortage_qty");
        });

        mb.Entity<MasterWorkload>(e =>
        {
            e.HasNoKey();
            e.ToView("v_master_workload");
            e.Property(x => x.MasterId).HasColumnName("master_id");
            e.Property(x => x.FullName).HasColumnName("full_name");
            e.Property(x => x.ActiveOrders).HasColumnName("active_orders");
            e.Property(x => x.CompletedOrders).HasColumnName("completed_orders");
        });

        mb.Entity<MonthlyRevenue>(e =>
        {
            e.HasNoKey();
            e.ToView("v_monthly_revenue");
            e.Property(x => x.Month).HasColumnName("month");
            e.Property(x => x.Revenue).HasColumnName("revenue");
            e.Property(x => x.PaidOrders).HasColumnName("paid_orders");
        });
    }
}
