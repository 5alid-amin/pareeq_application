using bareeq.DTOs.Auth;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System;

namespace bareeq.Controllers.Auth
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        /// <summary>
        /// Maps literal string role names provided in requests into their corresponding integer values defined by the schema.
        /// Manager = 0, Accountant = 1, Representative = 2, WarehouseManager = 3.
        /// Returns -1 if the role is unsupported.
        /// </summary>
        private int MapRoleToInteger(string role)
        {
            return role switch
            {
                "Manager" => 0,
                "Accountant" => 1,
                "Representative" => 2,
                "WarehouseManager" => 3,
                _ => -1
            };
        }

        /// <summary>
        /// Maps integer role values retrieved from the database back to standard literal string names.
        /// These standard strings are used for generating JWT claims and API responses.
        /// </summary>
        private string MapIntegerToRole(int roleValue)
        {
            return roleValue switch
            {
                0 => "Manager",
                1 => "Accountant",
                2 => "Representative",
                3 => "WarehouseManager",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Authenticates a user based on their email, password, and requested role.
        /// Validates credentials via BCrypt, generates an 8-hour JWT upon success, 
        /// and updates the user's LastLogin timestamp.
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            // 1. Verify that all required fields are present in the request body
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password) || string.IsNullOrEmpty(request.Role))
            {
                return BadRequest(new ErrorResponseDto { Message = "Missing required fields" });
            }

            // 2. Validate that the requested role string cleanly maps to a supported system role integer
            int requestedRoleInt = MapRoleToInteger(request.Role);
            if (requestedRoleInt == -1)
            {
                return BadRequest(new ErrorResponseDto { Message = "Unsupported role" });
            }

            // 3. Query the user by email from the database
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            
            // 4. Safely verify the submitted password against the stored BCrypt hash
            bool isPasswordValid = false;
            if (user != null && !string.IsNullOrEmpty(user.PasswordHash))
            {
                try
                {
                    isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
                }
                catch
                {
                    isPasswordValid = false;
                }
            }

            // 5. Ensure the user exists, is active, provided correct credentials, and holds the role they requested
            if (user == null || !user.IsActive || !isPasswordValid || user.Role != requestedRoleInt)
            {
                return Unauthorized(new ErrorResponseDto { Message = "Invalid credentials" });
            }

            // 6. Assemble the payload elements (Subject Claims) for the JWT token including userId, name, canonical role, and email
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? "");
            var canonicalRole = MapIntegerToRole(user.Role);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("userId", user.Id.ToString()),
                    new Claim("name", user.FullName),
                    new Claim("role", canonicalRole),
                    new Claim("email", user.Email),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Role, canonicalRole)
                }),
                Expires = DateTime.UtcNow.AddHours(8),
                Issuer = jwtSettings["Issuer"],
                Audience = jwtSettings["Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var securityToken = tokenHandler.CreateToken(tokenDescriptor);
            var token = tokenHandler.WriteToken(securityToken);

            // 7. Update the last login time tracker and persist the edit to the database
            user.LastLogin = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 8. Return the token directly with user profile fields formatted as specified by the contract
            return Ok(new LoginResponseDto
            {
                Token = token,
                Role = canonicalRole,
                Name = user.FullName,
                UserId = user.Id
            });
        }
    }
}
