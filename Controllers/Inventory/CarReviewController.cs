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
    public class CarReviewController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CarReviewController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. تجيب كل العربيات مع أسماء السواقين
        [HttpGet("vehicles")]
        public async Task<IActionResult> GetVehicles()
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.Employees) // الـ Driver هنا هو الموظف
                .Select(v => new VehicleSelectionDto
                {
                    VehicleId = v.VehicleId,
                    PlateNumber = v.VehicleName,
                    DriverName = v.Employees.Any() ? v.Employees.FirstOrDefault().FullName : "في انتظار تعيين سائق"
                })
                .ToListAsync();

            return Ok(vehicles);
        }

        //// 2. تجيب النواقص بناءً على الحد الأدنى لكل منتج مقارنة بمخزن العربية
        //[HttpGet("deficits/{vehicleId}")]
        //public async Task<IActionResult> GetDeficits(int vehicleId)
        //{
        //    // هنجيب كل المنتجات اللي ليها حد أدنى للعربيات أكبر من صفر
        //    var products = await _context.Products.Where(p => p.MinThresholdVehicle > 0).ToListAsync();

        //    // هنجيب المخزن الحالي للعربية دي
        //    var vehicleStocks = await _context.VehicleStocks
        //        .Where(vs => vs.VehicleId == vehicleId)
        //        .ToListAsync();

        //    // هنجيب المخزن الرئيسي عشان نعرف المتاح للشحن
        //    var mainStocks = await _context.MainStocks.ToListAsync();

        //    var deficits = vehicleStocks.Select(p =>
        //    {
        //        var currentStock = vehicleStocks.FirstOrDefault(vs => vs.ProductId == p.ProductId)?.CurrentQuantity ?? 0;
        //        var availableInMain = mainStocks.FirstOrDefault(ms => ms.ProductId == p.ProductId)?.CurrentQuantity ?? 0;

        //        return new DeficitItemDto
        //        {
        //            ProductId = p.ProductId,
        //            ProductName = p.حقخProductName,
        //            CurrentVehicleStock = currentStock,
        //            MinThreshold = p.MinThresholdVehicle ?? 0,
        //            MainStockAvailable = availableInMain
        //        };
        //    })
        //    .Where(d => d.CurrentVehicleStock < d.MinThreshold) // فلترة النواقص فقط
        //    .ToList();

        //    return Ok(deficits);
        //}

        [HttpGet("deficits/{vehicleId}")]
        public async Task<IActionResult> GetDeficits(int vehicleId)
        {
            // اللوجيك المعدل: الربط المباشر (Inner Join) عشان نجيب بضاعة العربية دي بس
            var deficitQuery = from vs in _context.VehicleStocks
                               where vs.VehicleId == vehicleId // فلتر العربية أولاً

                               // نربط مع المنتجات عشان نجيب الحد الأدنى والاسم
                               join p in _context.Products on vs.ProductId equals p.ProductId

                               // نربط مع المخزن الرئيسي (Left Join هنا عادي عشان نعرف المتاح)
                               join ms in _context.MainStocks on vs.ProductId equals ms.ProductId into mainGroup
                               from mStock in mainGroup.DefaultIfEmpty()

                                   // الشرط: هات اللي "ناقص" فعلاً في العربية دي مقارنة بحدها الأدنى
                               where (vs.CurrentQuantity ?? 0) < (p.MinThresholdVehicle ?? 0)

                               select new DeficitItemDto
                               {
                                   ProductId = p.ProductId,
                                   ProductName = p.ProductName,
                                   MinThreshold = p.MinThresholdVehicle ?? 0,
                                   CurrentVehicleStock = vs.CurrentQuantity ?? 0,
                                   MainStockAvailable = mStock != null ? mStock.CurrentQuantity ?? 0 : 0
                               };

            var results = await deficitQuery.ToListAsync();
            return Ok(results);
        }

        [HttpPost("load-item")]
        public async Task<IActionResult> LoadSingleItem([FromBody] SingleItemLoadDto request)
        {
            if (request.QuantityToLoad <= 0)
                return BadRequest("يجب أن تكون الكمية أكبر من صفر");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. التحقق من المخزن الرئيسي
                var mainStock = await _context.MainStocks
                    .FirstOrDefaultAsync(ms => ms.ProductId == request.ProductId);

                if (mainStock == null || mainStock.CurrentQuantity < request.QuantityToLoad)
                {
                    return BadRequest("الكمية غير كافية في المخزن الرئيسي");
                }

                // 2. تحديث المخزن الرئيسي (خصم)
                mainStock.CurrentQuantity -= request.QuantityToLoad;

                // 3. تحديث مخزن العربية (إضافة أو إنشاء)
                var vehicleStock = await _context.VehicleStocks
                    .FirstOrDefaultAsync(vs => vs.VehicleId == request.VehicleId && vs.ProductId == request.ProductId);

                if (vehicleStock != null)
                {
                    vehicleStock.CurrentQuantity += request.QuantityToLoad;
                }
                else
                {
                    _context.VehicleStocks.Add(new VehicleStock
                    {
                        VehicleId = request.VehicleId,
                        ProductId = request.ProductId,
                        CurrentQuantity = request.QuantityToLoad,
                    });
                }

                // 4. تسجيل حركة المخزن (Audit Log)
                _context.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = request.ProductId,
                    VehicleId = request.VehicleId,
                    Quantity = request.QuantityToLoad,
                    TransactionType = "صرف",
                    CreatedDate = DateTime.Now,
                    Notes = $"شحن منتج مفرد للسيارة رقم {request.VehicleId}"
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم شحن المنتج وتحديث المخازن بنجاح" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"حدث خطأ: {ex.Message}");
            }
        }
    }
}
