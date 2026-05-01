using bareeq.DTOs.Inventory;
using bareeq.Models;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReturnsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReturnsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. ميثود جلب السيارات
        [HttpGet("vehicles")]
        public async Task<IActionResult> GetVehicles()
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.Employees) 
                .Select(v => new VehicleSelectionDto
                {
                    VehicleId = v.VehicleId,
                    PlateNumber = v.VehicleName,
                    DriverName = v.Employees.Any() ? v.Employees.FirstOrDefault().FullName : "في انتظار تعيين سائق"
                })
                .ToListAsync();

            return Ok(vehicles);
        }

        [HttpGet("vehicle-available-products/{vehicleId}")]
        public async Task<IActionResult> GetAvailableProductsInVehicle(int vehicleId)
        {
            var availableProducts = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId && vs.CurrentQuantity > 0) // فلترة بالسيارة والكمية المتاحة
                .Select(vs => new VehicleProductDto
                {
                    ProductId = vs.ProductId,
                    ProductName = vs.Product.ProductName, // الوصول لاسم المنتج من الـ Navigation Property
                    CurrentQuantity = vs.CurrentQuantity
                })
                .ToListAsync();

            if (!availableProducts.Any())
            {
                return NotFound("لا توجد أصناف حالية في عهدة هذه السيارة");
            }

            return Ok(availableProducts);
        }

        // 2. ميثود تأكيد المرتجع (Logic الام)
        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmReturn([FromBody] ReturnRequestDto request)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var item in request.Items)
                {
                    // أ. تحديث مخزن العربية (ينقص في كل الحالات)
                    var vehicleStock = await _context.VehicleStocks
                        .FirstOrDefaultAsync(vs => vs.VehicleId == request.VehicleId && vs.ProductId == item.ProductId);

                    if (vehicleStock == null || vehicleStock.CurrentQuantity < item.Quantity)
                        return BadRequest($"الكمية المطلوبة للمنتج {item.ProductId} غير متوفرة في السيارة");

                    vehicleStock.CurrentQuantity -= item.Quantity;

                    // ب. تحديث المخزن الرئيسي (يزيد فقط لو مش تالف أو منتهي الصلاحية)
                    bool isLoss = item.Reason == "تالف" || item.Reason == "منتهي الصلاحية";
                    var mainStock = await _context.MainStocks
                        .FirstOrDefaultAsync(ms => ms.ProductId == item.ProductId);

                    int balanceBefore = mainStock?.CurrentQuantity ?? 0;

                    if (!isLoss)
                    {
                        if (mainStock != null)
                        {
                            mainStock.CurrentQuantity += item.Quantity;
                            mainStock.LastUpdated = DateTime.Now;
                        }
                    }

                    int balanceAfter = mainStock?.CurrentQuantity ?? balanceBefore;

                    // ج. تسجيل الحركة في جداول الـ Transactions
                    var invTransaction = new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        VehicleId = request.VehicleId,
                        Quantity = item.Quantity,
                        TransactionType = isLoss ? "صرف (هالك/مرتجع)" : "تزويد",
                        BalanceBefore = balanceBefore,
                        BalanceAfter = balanceAfter,
                        CreatedDate = DateTime.Now,
                        Notes = $"{item.Reason}: {item.Notes}"
                    };

                    _context.InventoryTransactions.Add(invTransaction);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تمت عملية المرتجع بنجاح" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"حدث خطأ أثناء المعالجة: {ex.Message}");
            }
        }
    }
}
