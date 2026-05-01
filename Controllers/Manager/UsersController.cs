using bareeq.DTOs.Manager;
using bareeq.Models;
using bareeq.Models.Managerial;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Manager
{
    [Route("api/[controller]")]
    [ApiController]
    // [Authorize(Roles = "1")] // يفضل تفعيل الحماية للمديرين فقط لاحقاً
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. جلب كل المستخدمين لعرضهم في الكروت
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDisplayDto>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.Employee) // عشان نجيب الاسم من جدول الموظفين
                .Select(u => new UserDisplayDto
                {
                    Id = u.Id,
                    FullName = u.Employee.FullName, // الربط مع جدول الموظف
                    Email = u.Email,
                    RoleValue = u.Role,
                    RoleName = ((UserRole)u.Role).ToString(),
                    AvatarUrl = u.AvatarUrl,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin
                })
                .ToListAsync();

            return Ok(users);
        }

        // 2. جلب قائمة الموظفين الذين ليس لديهم حسابات (للمودال الخاص بالإافة)
        [HttpGet("available-employees")]
        public async Task<IActionResult> GetAvailableEmployees()
        {
            // بنجيب الموظفين اللي الـ Id بتاعهم مش موجود في جدول الـ Users
            var existingUserEmployeeIds = await _context.Users.Select(u => u.EmployeeId).ToListAsync();

            var employees = await _context.Employees
                .Where(e => !existingUserEmployeeIds.Contains(e.EmployeeId))
                .Select(e => new { e.EmployeeId, e.FullName })
                .ToListAsync();

            return Ok(employees);
        }

        // 3. إضافة مستخدم جديد
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            // تأكد إن الإيميل مش متكرر
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("البريد الإلكتروني مستخدم بالفعل.");

            var user = new User
            {
                EmployeeId = dto.EmployeeId,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password), // تشفير الباسورد
                Role = (int)dto.Role,
                IsActive = dto.IsActive,
                AvatarUrl = dto.AvatarUrl,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم إنشاء الحساب بنجاح" });
        }

        // 4. تحديث بيانات مستخدم
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.Email = dto.Email;
            user.Role = (int)dto.Role;
            user.IsActive = dto.IsActive;
            if (!string.IsNullOrEmpty(dto.AvatarUrl)) user.AvatarUrl = dto.AvatarUrl;

            await _context.SaveChangesAsync();
            return Ok(new { message = "تم تحديث البيانات بنجاح" });
        }

        // 5. حذف مستخدم
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف الحساب بنجاح" });
        }
    }
}
