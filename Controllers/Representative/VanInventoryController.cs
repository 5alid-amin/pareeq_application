using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace bareeq.Controllers.Representative
{
    [ApiController]
    [Route("api/representative/van/inventory")]
    [Authorize(Roles = "Representative")]
    public class VanInventoryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VanInventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> GetInventory([FromQuery] string? search)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return NotFound(new { message = "Representative user not found." });
            }

            var assignedVehicle = await _context.Vehicles.AsNoTracking()
                .FirstOrDefaultAsync(v => v.RepresentativeUserId == userId);

            if (assignedVehicle == null)
            {
                return NotFound(new { message = "No assigned vehicle mapping found for representative." });
            }

            var query = _context.VehicleStocks.AsNoTracking()
                .Where(vs => vs.VehicleId == assignedVehicle.VehicleId);

            var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            if (normalizedSearch != null)
            {
                query = query.Where(vs => 
                    vs.Product.ProductName.ToLower().Contains(normalizedSearch.ToLower()) || 
                    (vs.Product.Barcode != null && vs.Product.Barcode.Contains(normalizedSearch))
                );
            }

            var inventoryItems = await query
                .Select(vs => new VanInventoryItemDto
                {
                    ProductId = vs.ProductId,
                    Barcode = vs.Product.Barcode ?? string.Empty,
                    ProductName = vs.Product.ProductName,
                    CurrentQuantity = vs.CurrentQuantity ?? 0,
                    MinQuantity = vs.Product.MinThresholdVehicle ?? 0,
                    SalePrice = vs.Product.SalePrice ?? 0m,
                    IsLowStock = (vs.CurrentQuantity ?? 0) <= (vs.Product.MinThresholdVehicle ?? 0)
                })
                .ToListAsync();

            inventoryItems = inventoryItems
                .OrderByDescending(i => i.IsLowStock)
                .ThenBy(i => i.ProductName)
                .ToList();

            return Ok(inventoryItems);
        }
    }
}
