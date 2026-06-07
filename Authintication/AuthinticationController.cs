using bareeq.DTOs.Authintication;
using bareeq.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace bareeq.Authintication
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthinticationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly JWTOption _jwtOptions;

        public AuthinticationController(ApplicationDbContext context, JWTOption jWTOption)
        {
            _context = context;
            _jwtOptions = jWTOption;
        }
        [HttpPost]
        [Route("login")]
        public ActionResult<string> Login( LoginDTO loginDTO)
        {

            var user = _context.Users
            .Include(u => u.Employee)
            .FirstOrDefault(u => u.Email == loginDTO.UserName && u.IsActive);

                if (user == null || !BCrypt.Net.BCrypt.Verify(loginDTO.Password, user.PasswordHash))
            {
                return Unauthorized("اسم المستخدم أو كلمة المرور غير صحيحة");
            }

            var employee = _context.Employees.Find(user.EmployeeId);
            var empname = employee?.FullName ?? "اسم غير معروف";


            var vehicle = _context.Vehicles.Find(user.Employee?.CurrentVehicle);
            var vihiclename = vehicle?.VehicleName ?? "بدون عربية";

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Issuer = _jwtOptions.Issuer,
                Audience = _jwtOptions.Audience,
                SigningCredentials = new SigningCredentials( new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey)),SecurityAlgorithms.HmacSha256),
                //-------user_info:
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new(ClaimTypes.Role, user.Role.ToString()),
                    new(ClaimTypes.Name,empname),
                    new Claim("VehicleId", user.Employee?.CurrentVehicle?.ToString() ?? "null"),
                    new Claim("VehicleName", vihiclename ?? "null")
                    
                })


            };
            var securityToken =  tokenHandler.CreateToken(tokenDescriptor);
            var accesstoken = tokenHandler.WriteToken(securityToken);
            return Ok(accesstoken);
        }
    }
}
