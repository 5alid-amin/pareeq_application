using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace bareeq.Controllers.Representative
{
    [ApiController]
    [Route("api/representative/restock-requests")]
    [Authorize(Roles = "Representative")]
    public class RestockRequestController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RestockRequestController(ApplicationDbContext context)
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

        private async Task<Vehicle?> GetAssignedVehicleAsync(int userId)
        {
            return await _context.Vehicles
                .FirstOrDefaultAsync(v => v.RepresentativeUserId == userId);
        }

        private const int StatusPending = 0;
        private const int StatusApproved = 1;
        private const int StatusRejected = 2;
        private const int StatusDelivered = 3;

        private string GetStatusName(int? status)
        {
            return status switch
            {
                0 => "Pending",
                1 => "Approved",
                2 => "Rejected",
                3 => "Delivered",
                _ => "Unknown"
            };
        }

        private string GetStatusLabel(int? status)
        {
            return status switch
            {
                0 => "معلق",
                1 => "موافق",
                2 => "مرفوض",
                3 => "تم التسليم",
                _ => "غير معروف"
            };
        }

        private RestockRequestDto MapToDto(RefillRequest request)
        {
            return new RestockRequestDto
            {
                RequestId = request.RequestId,
                ProductId = request.ProductId,
                ProductName = request.Product?.ProductName ?? "Unknown",
                RequestedQuantity = request.RequestedQuantity,
                CurrentQuantityInVehicle = request.CurrentQuantityInVehicle,
                RequestDate = request.RequestDate,
                Status = GetStatusName(request.Status),
                StatusLabel = GetStatusLabel(request.Status),
                Notes = request.AdminNotes
            };
        }

        private IActionResult BadRequestMessage(string message)
        {
            return BadRequest(new { message });
        }

        [HttpPost]
        public async Task<IActionResult> CreateRestockRequest([FromBody] CreateRestockRequestDto request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null)
            {
                return NotFound(new { message = "No assigned vehicle mapping found for representative." });
            }

            if (request.Items == null || !request.Items.Any())
            {
                return BadRequestMessage("Restock request must contain at least one item.");
            }

            foreach (var item in request.Items)
            {
                if (item.ProductId <= 0 || item.RequestedQuantity <= 0)
                {
                    return BadRequestMessage("ProductId and RequestedQuantity must be positive.");
                }
            }

            var duplicateIds = request.Items.GroupBy(x => x.ProductId).Where(g => g.Count() > 1).Select(y => y.Key).ToList();
            if (duplicateIds.Any())
            {
                return BadRequestMessage("Duplicate product lines are not allowed.");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var productIds = request.Items.Select(i => i.ProductId).ToList();
                var stocks = await _context.VehicleStocks
                    .Include(vs => vs.Product)
                    .Where(vs => vs.VehicleId == assignedVehicle.VehicleId && productIds.Contains(vs.ProductId))
                    .ToListAsync();

                var createdRequests = new List<RefillRequest>();

                foreach (var item in request.Items)
                {
                    var stock = stocks.FirstOrDefault(s => s.ProductId == item.ProductId);
                    if (stock == null)
                    {
                        return BadRequestMessage($"Product {item.ProductId} is not available in assigned van stock.");
                    }

                    var newRequest = new RefillRequest
                    {
                        ProductId = item.ProductId,
                        VehicleId = assignedVehicle.VehicleId,
                        RepId = userId.Value,
                        RequestedQuantity = item.RequestedQuantity,
                        CurrentQuantityInVehicle = stock.CurrentQuantity ?? 0,
                        RequestDate = DateTime.Now,
                        Status = StatusPending,
                        AdminNotes = item.Notes,
                        Product = stock.Product
                    };

                    _context.RefillRequests.Add(newRequest);
                    createdRequests.Add(newRequest);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new RestockCreateResponseDto
                {
                    CreatedCount = createdRequests.Count,
                    Requests = createdRequests.Select(MapToDto).ToList()
                });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while creating restock requests." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetRestockRequests()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null)
            {
                return NotFound(new { message = "No assigned vehicle mapping found for representative." });
            }

            var requests = await _context.RefillRequests.AsNoTracking()
                .Include(r => r.Product)
                .Where(r => r.VehicleId == assignedVehicle.VehicleId && r.RepId == userId.Value)
                .OrderByDescending(r => r.RequestDate)
                .ThenByDescending(r => r.RequestId)
                .ToListAsync();

            var dtos = requests.Select(MapToDto).ToList();
            return Ok(dtos);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRestockRequest(int id, [FromBody] UpdateRestockRequestDto request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null)
            {
                return NotFound(new { message = "Restock request not found." });
            }

            if (request.ProductId <= 0 || request.RequestedQuantity <= 0)
            {
                return BadRequestMessage("ProductId and RequestedQuantity must be positive.");
            }

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var targetRequest = await _context.RefillRequests
                    .Include(r => r.Product)
                    .FirstOrDefaultAsync(r => r.RequestId == id && r.VehicleId == assignedVehicle.VehicleId && r.RepId == userId.Value);

                if (targetRequest == null)
                {
                    return NotFound(new { message = "Restock request not found." });
                }

                if (targetRequest.Status != StatusPending)
                {
                    return BadRequestMessage("Only pending restock requests can be edited.");
                }

                var stock = await _context.VehicleStocks
                    .Include(vs => vs.Product)
                    .FirstOrDefaultAsync(vs => vs.VehicleId == assignedVehicle.VehicleId && vs.ProductId == request.ProductId);

                if (stock == null)
                {
                    return BadRequestMessage($"Product {request.ProductId} is not available in assigned van stock.");
                }

                targetRequest.ProductId = request.ProductId;
                targetRequest.RequestedQuantity = request.RequestedQuantity;
                targetRequest.CurrentQuantityInVehicle = stock.CurrentQuantity ?? 0;
                targetRequest.AdminNotes = request.Notes;
                targetRequest.Product = stock.Product; // Refresh for DTO

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(MapToDto(targetRequest));
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while updating the restock request." });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRestockRequest(int id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
            {
                return Unauthorized(new { message = "Invalid representative identity." });
            }

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null)
            {
                return NotFound(new { message = "Restock request not found." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var targetRequest = await _context.RefillRequests
                    .FirstOrDefaultAsync(r => r.RequestId == id && r.VehicleId == assignedVehicle.VehicleId && r.RepId == userId.Value);

                if (targetRequest == null)
                {
                    return NotFound(new { message = "Restock request not found." });
                }

                if (targetRequest.Status != StatusPending)
                {
                    return BadRequestMessage("Only pending restock requests can be deleted.");
                }

                _context.RefillRequests.Remove(targetRequest);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return NoContent();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while deleting the restock request." });
            }
        }
    }
}
