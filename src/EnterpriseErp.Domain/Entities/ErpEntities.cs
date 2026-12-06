namespace EnterpriseErp.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Admin";
    public string AllowedModules { get; set; } = "all";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class CompanySetting
{
    public int Id { get; set; } = 1;
    public string CompanyName { get; set; } = "TakweenOS";
    public string Currency { get; set; } = "EGP";
    public decimal DefaultTaxRate { get; set; } = 14m;
    public string? TaxNumber { get; set; }
    public string? CommercialRegister { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? InvoiceFooter { get; set; } = "شكراً لتعاملكم معنا";
}

public class Branch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
}

public class Warehouse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public Branch? Branch { get; set; }
}

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal CostPrice { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal ReorderLevel { get; set; } = 5m;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Party
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Customer";
    public string? Phone { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal CurrentBalance { get; set; }
}

public class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string InvoiceNumber { get; set; } = string.Empty;
    public string InvoiceType { get; set; } = "Sale";
    public Guid? PartyId { get; set; }
    public string PartyName { get; set; } = "عميل نقدي";
    public Guid? WarehouseId { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public List<InvoiceItem> Items { get; set; } = new();
}

public class InvoiceItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class Treasury
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "الخزينة الرئيسية";
    public decimal CurrentBalance { get; set; }
}

public class TreasuryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string VoucherNumber { get; set; } = string.Empty;
    public string TransactionType { get; set; } = "Receipt";
    public Guid TreasuryId { get; set; }
    public Guid? PartyId { get; set; }
    public string? PartyName { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
}

public class StockTransfer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TransferNumber { get; set; } = string.Empty;
    public Guid FromWarehouseId { get; set; }
    public Warehouse? FromWarehouse { get; set; }
    public Guid ToWarehouseId { get; set; }
    public Warehouse? ToWarehouse { get; set; }
    public DateTime TransferDate { get; set; } = DateTime.UtcNow;
    public List<StockTransferItem> Items { get; set; } = new();
}

public class StockTransferItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StockTransferId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public decimal Quantity { get; set; }
}

public class SystemNotification
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "info";
    public string Actor { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
