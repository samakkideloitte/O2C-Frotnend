using Microsoft.EntityFrameworkCore;
using O2C.Core.Entities;

namespace O2C.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // --- AppUser ---
        mb.Entity<AppUser>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.FullName).HasMaxLength(200);
        });

        // --- Product ---
        mb.Entity<Product>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.Sku).IsUnique();
            e.Property(p => p.Sku).HasMaxLength(50);
            e.Property(p => p.Name).HasMaxLength(300);
            e.Property(p => p.Price);
        });

        // --- Order ---
        mb.Entity<Order>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasIndex(o => o.OrderNumber).IsUnique();
            e.HasIndex(o => o.IdempotencyKey).IsUnique();
            e.HasIndex(o => o.CustomerId);

            e.Property(o => o.Total);
            e.Property(o => o.Subtotal);
            e.Property(o => o.ShippingCost);
            e.Property(o => o.Discount);

            e.HasOne(o => o.Customer)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // --- OrderLine ---
        mb.Entity<OrderLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.UnitPrice);
            e.Property(l => l.LineTotal);

            e.HasOne(l => l.Order)
                .WithMany(o => o.Lines)
                .HasForeignKey(l => l.OrderId);

            e.HasOne(l => l.Product)
                .WithMany()
                .HasForeignKey(l => l.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // --- Payment ---
        mb.Entity<Payment>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.IdempotencyKey).IsUnique();
            e.Property(p => p.Amount);
            e.Property(p => p.RefundedAmount);

            e.HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId);
        });

        // --- Shipment ---
        mb.Entity<Shipment>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasIndex(s => s.OrderId);

            e.HasOne(s => s.Order)
                .WithMany(o => o.Shipments)
                .HasForeignKey(s => s.OrderId);
        });

        // --- ShipmentEvent ---
        mb.Entity<ShipmentEvent>(e =>
        {
            e.HasKey(se => se.Id);
            e.HasOne(se => se.Shipment)
                .WithMany(s => s.Events)
                .HasForeignKey(se => se.ShipmentId);
        });

        // --- AuditEntry ---
        mb.Entity<AuditEntry>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.CorrelationId);
            e.HasIndex(a => new { a.EntityType, a.EntityId });

            e.HasOne(a => a.Order)
                .WithMany(o => o.AuditEntries)
                .HasForeignKey(a => a.OrderId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });

        SeedData(mb);
    }

    private static void SeedData(ModelBuilder mb)
    {
        // seed an admin user — password: Admin123!
        var adminId = Guid.Parse("a1b2c3d4-0000-0000-0000-000000000001");
        mb.Entity<AppUser>().HasData(new AppUser
        {
            Id = adminId,
            Email = "admin@o2c.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            FullName = "System Admin",
            Role = Core.Enums.UserRole.Admin,
            CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        // seed some products so the catalog isn't empty
        var products = new[]
        {
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000001"), Sku = "LAPTOP-001", Name = "ProBook 15 Laptop", Description = "15-inch ultrabook with 16GB RAM, 512GB SSD", Category = "Electronics", Price = 899.99m, StockQty = 45, ImageUrl = "/assets/products/laptop.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000002"), Sku = "MOUSE-001", Name = "Ergonomic Wireless Mouse", Description = "Bluetooth 5.0 ergonomic mouse with silent clicks", Category = "Accessories", Price = 34.99m, StockQty = 200, ImageUrl = "/assets/products/mouse.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000003"), Sku = "HDPHN-001", Name = "NoiseClear Pro Headphones", Description = "Active noise cancellation, 30-hour battery life", Category = "Electronics", Price = 179.99m, StockQty = 80, ImageUrl = "/assets/products/headphones.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000004"), Sku = "KYBRD-001", Name = "MechType 75% Keyboard", Description = "Mechanical keyboard, hot-swap switches, RGB backlight", Category = "Accessories", Price = 89.99m, StockQty = 120, ImageUrl = "/assets/products/keyboard.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000005"), Sku = "MNTR-001", Name = "UltraWide 34\" Monitor", Description = "3440x1440 IPS panel, 144Hz, USB-C hub", Category = "Electronics", Price = 549.99m, StockQty = 25, ImageUrl = "/assets/products/monitor.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000006"), Sku = "CHAIR-001", Name = "ErgoSit Pro Office Chair", Description = "Adjustable lumbar support, breathable mesh, 5-year warranty", Category = "Furniture", Price = 449.99m, StockQty = 35, ImageUrl = "client/src/assets/products/014445webp", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000007"), Sku = "DOCK-001", Name = "USB-C Docking Station", Description = "Triple display, 100W passthrough charging, 10Gbps", Category = "Accessories", Price = 129.99m, StockQty = 60, ImageUrl = "/assets/products/dock.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000008"), Sku = "WEBCAM-001", Name = "StreamCam 4K", Description = "4K 30fps webcam with built-in mic and ring light", Category = "Electronics", Price = 74.99m, StockQty = 150, ImageUrl = "/assets/products/webcam.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000009"), Sku = "BAG-001", Name = "TechPack Laptop Backpack", Description = "Water-resistant, fits up to 16-inch laptop, TSA-friendly", Category = "Accessories", Price = 59.99m, StockQty = 0, ImageUrl = "/assets/products/backpack.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new Product { Id = Guid.Parse("b0000000-0000-0000-0000-000000000010"), Sku = "DESK-001", Name = "StandUp Electric Desk", Description = "Motorized sit/stand desk, 48x24 inches, memory presets", Category = "Furniture", Price = 399.99m, StockQty = 18, ImageUrl = "/assets/products/desk.png", CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
        };
        mb.Entity<Product>().HasData(products);
    }
}
