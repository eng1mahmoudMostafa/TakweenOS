using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _db;
    public NotificationsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Notifications
            .OrderByDescending(n => n.Id)
            .Take(50)
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SystemNotification dto)
    {
        dto.CreatedAt = DateTime.UtcNow;
        _db.Notifications.Add(dto);
        await _db.SaveChangesAsync();
        return Ok(dto);
    }

    [HttpDelete]
    public async Task<IActionResult> ClearAll()
    {
        var all = await _db.Notifications.ToListAsync();
        _db.Notifications.RemoveRange(all);
        await _db.SaveChangesAsync();
        return Ok(new { message = "تم مسح الإشعارات" });
    }
}
