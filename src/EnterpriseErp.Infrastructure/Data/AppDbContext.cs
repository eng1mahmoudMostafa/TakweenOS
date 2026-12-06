using EnterpriseErp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<CompanySetting> CompanySettings => Set<CompanySetting>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Treasury> Treasuries => Set<Treasury>();
    public DbSet<TreasuryTransaction> TreasuryTransactions => Set<TreasuryTransaction>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();
    public DbSet<SystemNotification> Notifications => Set<SystemNotification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<StockTransfer>()
            .HasOne(t => t.FromWarehouse)
            .WithMany()
            .HasForeignKey(t => t.FromWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockTransfer>()
            .HasOne(t => t.ToWarehouse)
            .WithMany()
            .HasForeignKey(t => t.ToWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public static void SeedDefaults(AppDbContext db)
    {
        db.Database.EnsureCreated();

        if (!db.Users.Any())
        {
            db.Users.Add(new AppUser
            {
                FullName = "مدير النظام - تكوين",
                Email = "admin",
                PasswordHash = BCryptHash("admin123"),
                Role = "Admin",
                AllowedModules = "all"
            });
        }

        if (!db.CompanySettings.Any())
        {
            db.CompanySettings.Add(new CompanySetting
            {
                Id = 1,
                CompanyName = "TakweenOS",
                Currency = "EGP",
                DefaultTaxRate = 14m,
                InvoiceFooter = "نظام إدارة المؤسسات المتكامل - تكوين"
            });
        }

        if (!db.Branches.Any())
        {
            var mainBranch = new Branch { Name = "الفرع الرئيسي", Code = "HQ-01" };
            db.Branches.Add(mainBranch);
            db.Warehouses.Add(new Warehouse { Name = "المخزن الرئيسي", BranchId = mainBranch.Id });
        }

        if (!db.Treasuries.Any())
        {
            db.Treasuries.Add(new Treasury { Name = "الخزينة الرئيسية", CurrentBalance = 10000m });
        }

        db.SaveChanges();
    }

    public static string BCryptHash(string plain)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes("TK_SALT_" + plain));
        return Convert.ToBase64String(bytes);
    }
}
