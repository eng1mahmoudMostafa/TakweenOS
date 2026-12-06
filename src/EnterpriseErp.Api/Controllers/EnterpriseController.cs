using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/enterprise")]
public class EnterpriseController : ControllerBase
{
    private readonly AppDbContext _db;
    public EnterpriseController(AppDbContext db) => _db = db;

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var totalSales = await _db.Invoices.Where(i => i.InvoiceType == "Sale").SumAsync(i => (decimal?)i.TotalAmount) ?? 0m;
        var totalPurchases = await _db.Invoices.Where(i => i.InvoiceType == "Purchase").SumAsync(i => (decimal?)i.TotalAmount) ?? 0m;
        var treasuryBalance = await _db.Treasuries.SumAsync(t => (decimal?)t.CurrentBalance) ?? 0m;
        var productsCount = await _db.Products.CountAsync();
        var lowStockCount = await _db.Products.CountAsync(p => p.StockQuantity <= p.ReorderLevel);
        var recentLogs = await _db.AuditLogs.OrderByDescending(l => l.Id).Take(10).ToListAsync();

        return Ok(new { totalSales, totalPurchases, treasuryBalance, productsCount, lowStockCount, recentLogs });
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
    {
        var s = await _db.CompanySettings.FirstOrDefaultAsync() ?? new CompanySetting();
        return Ok(s);
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] CompanySetting dto)
    {
        var s = await _db.CompanySettings.FirstOrDefaultAsync();
        if (s == null) { _db.CompanySettings.Add(dto); }
        else
        {
            s.CompanyName = dto.CompanyName;
            s.Currency = dto.Currency;
            s.DefaultTaxRate = dto.DefaultTaxRate;
            s.TaxNumber = dto.TaxNumber;
            s.CommercialRegister = dto.CommercialRegister;
            s.Phone = dto.Phone;
            s.Address = dto.Address;
            s.InvoiceFooter = dto.InvoiceFooter;
        }
        await _db.SaveChangesAsync();
        return Ok(s ?? dto);
    }

    [HttpGet("branches")]
    public async Task<IActionResult> GetBranches() => Ok(await _db.Branches.ToListAsync());

    [HttpPost("branches")]
    public async Task<IActionResult> CreateBranch([FromBody] Branch dto)
    {
        _db.Branches.Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpGet("warehouses")]
    public async Task<IActionResult> GetWarehouses() =>
        Ok(await _db.Warehouses.Include(w => w.Branch).ToListAsync());

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse([FromBody] Warehouse dto)
    {
        _db.Warehouses.Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpGet("treasuries")]
    public async Task<IActionResult> GetTreasuries() => Ok(await _db.Treasuries.ToListAsync());

    [HttpGet("treasury-transactions")]
    public async Task<IActionResult> GetTransactions() =>
        Ok(await _db.TreasuryTransactions.OrderByDescending(t => t.TransactionDate).ToListAsync());

    [HttpPost("treasury-transactions")]
    public async Task<IActionResult> CreateTransaction([FromBody] TreasuryTransaction dto)
    {
        var tr = await _db.Treasuries.FindAsync(dto.TreasuryId);
        if (tr == null) return BadRequest(new { message = "الخزينة غير موجودة" });

        dto.VoucherNumber = $"VCH-{DateTime.UtcNow:yyyyMMddHHmmss}";
        dto.TransactionDate = DateTime.UtcNow;

        if (dto.PartyId.HasValue)
        {
            var party = await _db.Parties.FindAsync(dto.PartyId.Value);
            if (party != null)
            {
                dto.PartyName = party.Name;
                if (dto.TransactionType == "Receipt") party.CurrentBalance -= dto.Amount;
                else party.CurrentBalance += dto.Amount;
            }
        }

        if (dto.TransactionType == "Receipt") tr.CurrentBalance += dto.Amount;
        else
        {
            if (tr.CurrentBalance < dto.Amount)
                return BadRequest(new { message = "رصيد الخزينة غير كافٍ لإتمام الصرف" });
            tr.CurrentBalance -= dto.Amount;
        }

        _db.TreasuryTransactions.Add(dto);
        _db.AuditLogs.Add(new AuditLog { Action = dto.TransactionType, EntityName = "Treasury", Details = $"سند {dto.VoucherNumber} بمبلغ {dto.Amount}" });
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpGet("transfers")]
    public async Task<IActionResult> GetTransfers() =>
        Ok(await _db.StockTransfers.Include(t => t.FromWarehouse).Include(t => t.ToWarehouse).Include(t => t.Items).OrderByDescending(t => t.TransferDate).ToListAsync());

    [HttpPost("transfers")]
    public async Task<IActionResult> CreateTransfer([FromBody] StockTransfer dto)
    {
        if (dto.FromWarehouseId == dto.ToWarehouseId)
            return BadRequest(new { message = "لا يمكن التحويل لنفس المخزن" });

        dto.TransferNumber = $"TR-{DateTime.UtcNow:yyyyMMddHHmmss}";
        dto.TransferDate = DateTime.UtcNow;

        foreach (var item in dto.Items)
        {
            var prod = await _db.Products.FindAsync(item.ProductId);
            if (prod != null)
            {
                item.ProductName = prod.Name;
                item.Barcode = prod.Barcode;
            }
        }

        _db.StockTransfers.Add(dto);
        _db.AuditLogs.Add(new AuditLog { Action = "Transfer", EntityName = "Inventory", Details = $"إذن تحويل {dto.TransferNumber}" });
        await _db.SaveChangesAsync();
        return Ok(dto);
    }
}
