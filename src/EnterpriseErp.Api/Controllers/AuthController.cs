using EnterpriseErp.Domain.Entities;
using EnterpriseErp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseErp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    public AuthController(AppDbContext db) => _db = db;

    public record LoginDto(string? Email, string? UserName, string? Username, string Password);
    public record CreateUserDto(string FullName, string Email, string Password, string Role, string AllowedModules);
    public record UpdatePermsDto(Guid UserId, string Role, string AllowedModules);
    public record ChangePassDto(Guid UserId, string NewPassword);
    public record UpdateUserDto(Guid UserId, string FullName, string Email);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var id = (dto.Email ?? dto.UserName ?? dto.Username ?? "").Trim().ToLower();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new { message = "يرجى إدخال اسم المستخدم وكلمة المرور" });

        var hash = AppDbContext.BCryptHash(dto.Password);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == id && u.PasswordHash == hash);
        if (user == null)
            return Unauthorized(new { message = "بيانات الدخول غير صحيحة" });

        return Ok(new
        {
            token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            user = new { user.Id, user.FullName, user.Email, user.Role, user.AllowedModules }
        });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var list = await _db.Users
            .Select(u => new { u.Id, u.FullName, u.Email, u.Role, u.AllowedModules })
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new { message = "جميع الحقول مطلوبة" });

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower()))
            return BadRequest(new { message = "اسم المستخدم مسجل مسبقاً" });

        var user = new AppUser
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim(),
            PasswordHash = AppDbContext.BCryptHash(dto.Password),
            Role = dto.Role,
            AllowedModules = dto.AllowedModules
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new { message = "تم إضافة المستخدم بنجاح", user.Id });
    }

    [HttpPut("permissions")]
    public async Task<IActionResult> UpdatePermissions([FromBody] UpdatePermsDto dto)
    {
        var user = await _db.Users.FindAsync(dto.UserId);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود" });
        user.Role = dto.Role;
        user.AllowedModules = dto.AllowedModules;
        await _db.SaveChangesAsync();
        return Ok(new { message = "تم تحديث الصلاحيات بنجاح" });
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePassDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
            return BadRequest(new { message = "كلمة المرور يجب ألا تقل عن 6 أحرف" });

        var user = await _db.Users.FindAsync(dto.UserId);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود" });
        user.PasswordHash = AppDbContext.BCryptHash(dto.NewPassword);
        await _db.SaveChangesAsync();
        return Ok(new { message = "تم تغيير كلمة المرور بنجاح" });
    }

    [HttpPut("update-user")]
    public async Task<IActionResult> UpdateUser([FromBody] UpdateUserDto dto)
    {
        var user = await _db.Users.FindAsync(dto.UserId);
        if (user == null) return NotFound(new { message = "المستخدم غير موجود" });
        if (!string.IsNullOrWhiteSpace(dto.FullName)) user.FullName = dto.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Email)) user.Email = dto.Email.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { message = "تم تحديث بيانات الحساب بنجاح" });
    }
}
