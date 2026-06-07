using bareeq.DTOs.Manager;
using bareeq.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using bareeq.Data.Manager;

namespace bareeq.Controllers.Manager
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDisplayDto>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.Employee)
                .Select(u => new UserDisplayDto
                {
                    Id = u.Id,
                    FullName = u.Employee.FullName,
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

       
        [HttpGet("available-employees")]
        public async Task<IActionResult> GetAvailableEmployees()
        {
           
            var existingUserEmployeeIds = await _context.Users.Select(u => u.EmployeeId).ToListAsync();

            var employees = await _context.Employees
                .Where(e => !existingUserEmployeeIds.Contains(e.EmployeeId))
                .Select(e => new { e.EmployeeId, e.FullName })
                .ToListAsync();

            return Ok(employees);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("البريد الإلكتروني مستخدم بالفعل.");

            var user = new User
            {
                EmployeeId = dto.EmployeeId,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password), 
                Role = (int)dto.Role,
                IsActive = dto.IsActive,
                //AvatarUrl = dto.AvatarUrl,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم إنشاء الحساب بنجاح" });
        }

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
