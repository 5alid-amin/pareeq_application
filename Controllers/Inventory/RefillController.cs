using bareeq.DTOs.Inventory;
using bareeq.Models;
using bareeq.Models.Car;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class RefillRequestsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RefillRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. ميثود الـ Get اللي بتدعم الفلترة (IQueryable)
        [HttpGet]
        public IActionResult GetRequests([FromQuery] int? status, [FromQuery] int? vehicleId, [FromQuery] string? search)
        {
            var query = _context.RefillRequests
                .Include(r => r.Product)
                .Include(r => r.Vehicle)
                .AsQueryable();

            //var currentquantity = _context.VehicleStocks.Where(r => r.VehicleId == query.vehicle.vhecleid).select();
            // الفلترة بناءً على الحالة
            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            // الفلترة بناءً على العربية
            if (vehicleId.HasValue)
                query = query.Where(r => r.VehicleId == vehicleId.Value);

            // البحث بالاسم أو رقم اللوحة
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(r => r.Vehicle.VehicleName.Contains(search) ||
                                         r.Product.ProductName.Contains(search));
            }

            var result = query.Select(r => new RefillRequestDto
            {
                RequestId = r.RequestId,
                ProductName = r.Product.ProductName, // بافتراض وجود حقل Name في الموديل
                VehicleName = r.Vehicle.VehicleName,
                PlateNumber = r.Vehicle.PlateNumber,
                RequestedQuantity = r.RequestedQuantity,
                VehicleCurrentQuantity = r.CurrentQuantityInVehicle,
                RequestDate = r.RequestDate,
                Status = r.Status ?? 0,
                AdminNotes = r.AdminNotes
            });

            return Ok(result); // الـ IQueryable هيتنفذ هنا عند الـ Serialization
        }

        // 2. ميثود تحديث الحالة وتنفيذ عمليات المخزن
        [HttpPut("update-status")]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateRefillStatusDto dto)
        {
            var request = await _context.RefillRequests
                .Include(r => r.Product)
                .ThenInclude(p => p.MainStock)
                .FirstOrDefaultAsync(r => r.RequestId == dto.RequestId);

            if (request == null) return NotFound("الطلب غير موجود");

            if (dto.NewStatus == 2) // تأكيد التسليم
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 1. التأكد من وجود رصيد في المخزن الرئيسي
                    if (request.Product.MainStock.CurrentQuantity < request.RequestedQuantity)
                        return BadRequest("الرصيد في المخزن الرئيسي غير كافٍ");

                    // --- أ- تحديث المخزن الرئيسي وتسجيل حركة "صرف" واحدة فقط ---
                    int mainBalanceBefore = request.Product.MainStock.CurrentQuantity ?? 0;
                    request.Product.MainStock.CurrentQuantity -= request.RequestedQuantity;
                    int mainBalanceAfter = request.Product.MainStock.CurrentQuantity ?? 0;

                    _context.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductId = request.ProductId,
                        VehicleId = request.VehicleId, // سجلنا العربية هنا كمرجع للحركة
                        TransactionType = "صرف",
                        Quantity = request.RequestedQuantity,
                        BalanceBefore = mainBalanceBefore,
                        BalanceAfter = mainBalanceAfter,
                        CreatedDate = DateTime.Now,
                        Notes = $"صرف لتموين المركبة {request.VehicleId} - طلب رقم {request.RequestId}"
                    });

                    // --- ب- تحديث مخزن العربية (بدون تسجيل حركة في جدول الترانس) ---
                    var vehicleStock = await _context.VehicleStocks
                        .FirstOrDefaultAsync(vs => vs.VehicleId == request.VehicleId && vs.ProductId == request.ProductId);

                    if (vehicleStock != null)
                    {
                        vehicleStock.CurrentQuantity += request.RequestedQuantity;
                    }
                    else
                    {
                        _context.VehicleStocks.Add(new VehicleStock
                        {
                            VehicleId = request.VehicleId,
                            ProductId = request.ProductId,
                            CurrentQuantity = request.RequestedQuantity,
                            ProductStatus = "Active"
                        });
                    }

                    // --- ج- تحديث حالة الطلب ---
                    request.Status = dto.NewStatus;
                    request.AdminNotes = dto.AdminNotes;

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Ok("تم تأكيد التسليم وتحديث المخازن بنجاح (حركة صرف واحدة)");
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return StatusCode(500, "حدث خطأ: " + ex.Message);
                }
            }
            else
            {
                request.Status = dto.NewStatus;
                request.AdminNotes = dto.AdminNotes;
                await _context.SaveChangesAsync();
                return Ok("تم تحديث حالة الطلب");
            }
        }
    }
}
