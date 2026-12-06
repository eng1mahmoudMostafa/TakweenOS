using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/sales")]
public class SalesController : ControllerBase
{
    private readonly AppDbContext _db;
    public SalesController(AppDbContext db) => _db = db;

    [HttpGet("parties")]
    public async Task<IActionResult> GetParties([FromQuery] string? type = null)
    {
        var q = _db.Parties.AsQueryable();
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(p => p.Type == type);
        return Ok(await q.ToListAsync());
    }

    [HttpPost("parties")]
    public async Task<IActionResult> CreateParty([FromBody] Party dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "اسم العميل أو المورد مطلوب" });

        dto.CurrentBalance = dto.OpeningBalance;
        _db.Parties.Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpGet("parties/{id:guid}/statement")]
    public async Task<IActionResult> GetPartyStatement(Guid id)
    {
        var party = await _db.Parties.FindAsync(id);
        if (party == null) return NotFound(new { message = "الطرف غير موجود" });

        var invoices = await _db.Invoices.Where(i => i.PartyId == id).ToListAsync();
        var vouchers = await _db.TreasuryTransactions.Where(v => v.PartyId == id).ToListAsync();

        var movements = new List<object>();
        foreach (var inv in invoices)
        {
            movements.Add(new
            {
                date = inv.InvoiceDate,
                reference = inv.InvoiceNumber,
                description = inv.InvoiceType == "Sale" ? "فاتورة مبيعات" : "فاتورة مشتريات",
                debit = inv.InvoiceType == "Sale" ? inv.TotalAmount : 0m,
                credit = inv.InvoiceType == "Purchase" ? inv.TotalAmount : 0m
            });
        }
        foreach (var v in vouchers)
        {
            movements.Add(new
            {
                date = v.TransactionDate,
                reference = v.VoucherNumber,
                description = v.Notes ?? (v.TransactionType == "Receipt" ? "سند قبض" : "سند صرف"),
                debit = v.TransactionType == "Payment" ? v.Amount : 0m,
                credit = v.TransactionType == "Receipt" ? v.Amount : 0m
            });
        }

        return Ok(new { party, movements });
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices([FromQuery] string? type = null)
    {
        var q = _db.Invoices.Include(i => i.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(i => i.InvoiceType == type);
        return Ok(await q.OrderByDescending(i => i.InvoiceDate).ToListAsync());
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] Invoice dto)
    {
        if (dto.Items == null || !dto.Items.Any())
            return BadRequest(new { message = "الفاتورة لا تحتوي على أصناف" });

        bool isSale = dto.InvoiceType == "Sale";
        dto.InvoiceNumber = $"{(isSale ? "INV" : "PUR")}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        dto.InvoiceDate = DateTime.UtcNow;

        decimal sub = 0m;
        foreach (var item in dto.Items)
        {
            var prod = await _db.Products.FindAsync(item.ProductId);
            if (prod == null) continue;

            if (isSale && prod.StockQuantity < item.Quantity)
                return BadRequest(new { message = $"الكمية المتاحة من ({prod.Name}) هي {prod.StockQuantity} فقط" });

            prod.StockQuantity += isSale ? -item.Quantity : item.Quantity;
            item.ProductName = prod.Name;
            item.Barcode = prod.Barcode;
            sub += item.Quantity * item.UnitPrice;
        }

        dto.SubTotal = sub;
        var afterDiscount = Math.Max(0m, sub - dto.DiscountAmount);
        dto.TaxAmount = Math.Round(afterDiscount * (dto.TaxRate / 100m), 2);
        dto.TotalAmount = afterDiscount + dto.TaxAmount;

        if (dto.PartyId.HasValue)
        {
            var party = await _db.Parties.FindAsync(dto.PartyId.Value);
            if (party != null)
            {
                dto.PartyName = party.Name;
                if (dto.PaymentMethod == "Credit")
                    party.CurrentBalance += isSale ? dto.TotalAmount : -dto.TotalAmount;
            }
        }
        else
        {
            dto.PartyName = isSale ? "عميل نقدي مباشر" : "مورد نقدي";
        }

        if (dto.PaymentMethod == "Cash")
        {
            var tr = await _db.Treasuries.FirstOrDefaultAsync();
            if (tr != null)
                tr.CurrentBalance += isSale ? dto.TotalAmount : -dto.TotalAmount;
        }

        _db.Invoices.Add(dto);
        _db.AuditLogs.Add(new AuditLog { Action = dto.InvoiceType, EntityName = "Invoice", Details = $"فاتورة {dto.InvoiceNumber} بقيمة {dto.TotalAmount}" });
        await _db.SaveChangesAsync();
        return Ok(dto);
    }
}
