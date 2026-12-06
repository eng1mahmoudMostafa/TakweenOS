using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/ai")]
public class AiAssistantController : ControllerBase
{
    private readonly AppDbContext _db;
    public AiAssistantController(AppDbContext db) => _db = db;

    public record AskDto(string Message);

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskDto dto)
    {
        var msg = (dto.Message ?? "").Trim();
        if (string.IsNullOrWhiteSpace(msg))
            return Ok(new { reply = "اكتب سؤالك أو الأمر وسأنفذه فوراً." });

        var addCust = Regex.Match(msg, @"اضف\s+عميل\s+(.+?)\s+(01\d{9})(?:\s+رصيد\s+(\d+(?:\.\d+)?))?");
        if (addCust.Success)
        {
            var name = addCust.Groups[1].Value.Trim();
            var phone = addCust.Groups[2].Value.Trim();
            var bal = addCust.Groups[3].Success ? decimal.Parse(addCust.Groups[3].Value) : 0m;
            _db.Parties.Add(new Party { Name = name, Type = "Customer", Phone = phone, OpeningBalance = bal, CurrentBalance = bal });
            await _db.SaveChangesAsync();
            return Ok(new { reply = $"✅ تم إضافة العميل ({name}) برقم {phone} ورصيد افتتاحي {bal:N2}." });
        }

        var addProd = Regex.Match(msg, @"اضف\s+صنف\s+(.+?)\s+سعر\s+(\d+(?:\.\d+)?)(?:\s+كمية\s+(\d+(?:\.\d+)?))?");
        if (addProd.Success)
        {
            var name = addProd.Groups[1].Value.Trim();
            var price = decimal.Parse(addProd.Groups[2].Value);
            var qty = addProd.Groups[3].Success ? decimal.Parse(addProd.Groups[3].Value) : 0m;
            _db.Products.Add(new Product { Name = name, UnitPrice = price, CostPrice = Math.Round(price * 0.8m, 2), StockQuantity = qty });
            await _db.SaveChangesAsync();
            return Ok(new { reply = $"✅ تم إضافة الصنف ({name}) بسعر بيع {price:N2} وكمية {qty}." });
        }

        if (msg.Contains("خزينة") || msg.Contains("الخزينة") || msg.Contains("ملخص"))
        {
            var sales = await _db.Invoices.Where(i => i.InvoiceType == "Sale").SumAsync(i => (decimal?)i.TotalAmount) ?? 0m;
            var purchases = await _db.Invoices.Where(i => i.InvoiceType == "Purchase").SumAsync(i => (decimal?)i.TotalAmount) ?? 0m;
            var cash = await _db.Treasuries.SumAsync(t => (decimal?)t.CurrentBalance) ?? 0m;
            var items = await _db.Products.CountAsync();
            return Ok(new { reply = $"📊 ملخص الوضع الحالي:
• رصيد الخزائن: {cash:N2}
• إجمالي المبيعات: {sales:N2}
• إجمالي المشتريات: {purchases:N2}
• عدد الأصناف المسجلة: {items}" });
        }

        var custQuery = Regex.Match(msg, @"(?:حساب|رصيد)\s+عميل\s+(.+)");
        if (custQuery.Success)
        {
            var qName = custQuery.Groups[1].Value.Trim();
            var party = await _db.Parties.FirstOrDefaultAsync(p => p.Name.Contains(qName));
            if (party == null) return Ok(new { reply = $"لم أجد عميلاً باسم ({qName})." });
            return Ok(new { reply = $"👤 العميل: {party.Name}
• الهاتف: {party.Phone ?? "-"}
• الرصيد الحالي: {party.CurrentBalance:N2}" });
        }

        return Ok(new { reply = "يمكنني مساعدتك في:
1. ملخص المبيعات والخزينة
2. حساب عميل <الاسم>
3. اضف عميل <الاسم> <رقم الهاتف> رصيد <المبلغ>
4. اضف صنف <الاسم> سعر <السعر> كمية <الكمية>" });
    }
}
