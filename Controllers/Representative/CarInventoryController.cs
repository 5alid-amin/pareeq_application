using bareeq.Data;
using bareeq.Data.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.DTOs.Representative
{
    [ApiController]
    [Route("api/[controller]")]
    public class CarInventoryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CarInventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("inventory/{vehicleId}")]
        public async Task<ActionResult<IEnumerable<VehicleStockResponseDTO>>> GetVehicleInventory(int vehicleId)
        {
            var inventory = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId)
                .Include(vs => vs.Product) 
                .Select(vs => new VehicleStockResponseDTO
                {
                    ProductId = vs.ProductId,
                    ProductName = vs.Product.ProductName,
                    CurrentQuantity = vs.CurrentQuantity ?? 0,
                    MinThresholdVehicle = vs.Product.MinThresholdVehicle ?? 0,
                    SalePrice = vs.Product.SalePrice ?? 0
                })
                .ToListAsync();

            if (inventory == null) return NotFound("لا يوجد مخزون لهذه المركبة");

            return Ok(inventory);
        }

       
        [HttpPost("refill-request")]
        public async Task<IActionResult> CreateRefillRequest([FromBody] CreateRefillRequestDTO dto)
        {
            var representative = await _context.Employees
                .FirstOrDefaultAsync(e => e.CurrentVehicle == dto.VehicleId && e.JobTitle == "مندوب");

            if (representative == null)
            {
                return BadRequest("لم يتم العثور على مندوب معين لهذه المركبة حالياً.");
            }

            var currentStock = await _context.VehicleStocks
                .FirstOrDefaultAsync(vs => vs.VehicleId == dto.VehicleId && vs.ProductId == dto.ProductId);

            var refillRequest = new RefillRequest
            {
                ProductId = dto.ProductId,
                VehicleId = dto.VehicleId,
                RepId = representative.EmployeeId, 
                RequestedQuantity = dto.RequestedQuantity,
                CurrentQuantityInVehicle = currentStock?.CurrentQuantity ?? 0,
                RequestDate = DateTime.Now,
                Status = 0 
            };

            _context.RefillRequests.Add(refillRequest);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "تم إرسال الطلب بنجاح",
                repName = representative.FullName
            });
        }

        //----------------------------------------------------------------------------------------------------------------
        [HttpGet("products-lookup")]
        public async Task<ActionResult<IEnumerable<ProductLookupDto>>> GetProductsLookup()
        {
            return await _context.Products
                .Select(p => new ProductLookupDto
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName
                })
                .ToListAsync();
        }

        [HttpGet("pending-requests/{vehicleId}")]
        public async Task<ActionResult<IEnumerable<PendingRequestDto>>> GetPendingRequests(int vehicleId)
        {
            return await _context.RefillRequests
                .Where(r => r.VehicleId == vehicleId && r.Status == 0) 
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new PendingRequestDto
                {
                    RequestId = r.RequestId,
                    ProductName = r.Product.ProductName,
                    RequestedQuantity = r.RequestedQuantity,
                    RequestDate = r.RequestDate,
                    Status = r.Status ?? 0,
                    AdminNotes = r.AdminNotes
                })
                .ToListAsync();
        }
        [HttpPut("update-request/{id}")]
        public async Task<IActionResult> UpdateRefillRequest(int id, [FromBody] UpdateRefillRequestDto updateDto)
        {
            var request = await _context.RefillRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound(new { message = "الطلب غير موجود" });
            }

            if (request.Status != 0)
            {
                return BadRequest(new { message = "لا يمكن تعديل طلب تم اتخاذ إجراء فيه (مقبول أو مرفوض)" });
            }

            request.ProductId = updateDto.ProductId;
            request.RequestedQuantity = updateDto.RequestedQuantity;
            request.RequestDate = DateTime.Now; 

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "تم تحديث الطلب بنجاح" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "حدث خطأ أثناء التحديث", detail = ex.Message });
            }
        }
    }
}
