using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController : ControllerBase
{
    private readonly AppDbContext _db;
    public InventoryController(AppDbContext db) => _db = db;

    public record UpdatePriceDto(decimal UnitPrice, decimal CostPrice);

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts() =>
        Ok(await _db.Products.OrderByDescending(p => p.CreatedAt).ToListAsync());

    [HttpGet("products/by-barcode/{code}")]
    public async Task<IActionResult> GetByBarcode(string code)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Barcode == code);
        if (p == null) return NotFound(new { message = "لم يتم العثور على صنف بهذا الباركود" });
        return Ok(p);
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] Product dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "اسم الصنف مطلوب" });

        dto.Name = dto.Name.Trim();
        dto.Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim();
        _db.Products.Add(dto);
        _db.AuditLogs.Add(new AuditLog { Action = "Create", EntityName = "Product", Details = $"إضافة صنف {dto.Name}" });
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpPut("products/{id:guid}")]
    public async Task<IActionResult> UpdatePrice(Guid id, [FromBody] UpdatePriceDto dto)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "الصنف غير موجود" });
        p.UnitPrice = dto.UnitPrice;
        p.CostPrice = dto.CostPrice;
        await _db.SaveChangesAsync();
        return Ok(p);
    }
}
