using bareeq.DTOs.Inventory;
using bareeq.Models;
using bareeq.Models.Car;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class CarLoadController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CarLoadController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. جلب ملخص السيارات للداشبورد الرئيسية
        [HttpGet("vehicles-summary")]
        public async Task<ActionResult<IEnumerable<VehicleSummaryDTO>>> GetVehiclesSummary()
        {
            var vehicles = await _context.Vehicles
                .Include(v => v.VehicleStocks)
                    .ThenInclude(vs => vs.Product)
                .Include(v => v.Employees) // لازم نعمل إنكلود للموظفين
                .Select(v => new VehicleSummaryDTO
                {
                    VehicleId = v.VehicleId,
                    VehicleName = v.VehicleName,
                    PlateNumber = v.PlateNumber,
                    Status = v.Status,

                    // التعديل هنا: بنشوف أول موظف مرتبطة بيه السيارة دي
                    DriverName = v.Employees.Any()
                                 ? v.Employees.FirstOrDefault().FullName
                                 : "في انتظار تعيين سائق",

                    TotalItemsCount = v.VehicleStocks.Count,
                    LowStockItemsCount = v.VehicleStocks.Count(vs => vs.CurrentQuantity <= vs.Product.MinThresholdVehicle),
                    TotalStockValue = v.VehicleStocks.Sum(vs => (vs.CurrentQuantity ?? 0) * (vs.Product.SalePrice ?? 0))

                }).ToListAsync();

            return Ok(vehicles);
        }


        [HttpGet("vehicle-inventory/{vehicleId}")]
        public async Task<ActionResult<VehicleStockPageDTO>> GetVehicleInventory(int vehicleId)
        {
            // 1. جلب بيانات المخزون للسيارة مع بيانات المنتجات
            var stockItems = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId)
                .Include(vs => vs.Product)
                .ToListAsync();

            if (stockItems == null) return NotFound("لا يوجد مخزون لهذه السيارة");

            // 2. تحويل البيانات للـ DTO وحساب الملخص
            var response = new VehicleStockPageDTO
            {
                TotalItems = stockItems.Count,
                GoodStockCount = stockItems.Count(s => s.ProductStatus == "جيد"),
                LowStockCount = stockItems.Count(s => s.ProductStatus == "منخفض"),
                TotalStockValue = stockItems.Sum(s => (s.CurrentQuantity ?? 0) * (s.Product.SalePrice ?? 0)),

                Items = stockItems.Select(s => new VehicleStockItemDTO
                {
                    ProductId = s.ProductId,
                    ProductBarcode = s.Product.Barcode,
                    ProductName = s.Product.ProductName,
                    CurrentQuantity = s.CurrentQuantity ?? 0,
                    MinThreshold = s.Product.MinThresholdVehicle ?? 0,
                    SalePrice = s.Product.SalePrice ?? 0,
                    TotalLineValue = (s.CurrentQuantity ?? 0) * (s.Product.SalePrice ?? 0),
                    Status = s.ProductStatus
                }).ToList()
            };

            return Ok(response);
        }
        // 2. جلب المنتجات المتاحة في المخزن الرئيسي (لعملية التحميل)
        [HttpGet("available-products")]
        public async Task<ActionResult<IEnumerable<ProductForLoadDTO>>> GetAvailableProducts()
        {
            var products = await _context.Products
                .Include(p => p.MainStock)
                .Select(p => new ProductForLoadDTO
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    SalePrice = p.SalePrice ?? 0,
                    AvailableInMainStock = p.MainStock != null ? p.MainStock.CurrentQuantity ?? 0 : 0
                }).ToListAsync();

            return Ok(products);
        }

        // 3. العملية الكبرى: تحميل سيارة بالبضاعة (Transaction)
        [HttpPost("load-vehicle")]
        public async Task<IActionResult> LoadVehicle([FromBody] LoadRequestDTO request)
        {
            if (request == null || !request.Items.Any()) return BadRequest("طلب غير صالح");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var item in request.Items)
                {
                    // 1. جلب بيانات الصنف مع المخزن الرئيسي
                    var productInfo = await _context.Products
                        .Include(p => p.MainStock)
                        .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                    if (productInfo == null || productInfo.MainStock == null || productInfo.MainStock.CurrentQuantity < item.Quantity)
                    {
                        return BadRequest($"الكمية المطلوبة للصنف {item.ProductId} غير متاحة");
                    }

                    // 2. تحديث المخزن الرئيسي
                    int balanceBeforeMain = productInfo.MainStock.CurrentQuantity ?? 0;
                    productInfo.MainStock.CurrentQuantity -= item.Quantity;
                    int balanceAfterMain = productInfo.MainStock.CurrentQuantity ?? 0;

                    // 3. تحديث مخزن السيارة (VehicleStock)
                    var vehicleStock = await _context.VehicleStocks
                        .FirstOrDefaultAsync(vs => vs.VehicleId == request.VehicleId && vs.ProductId == item.ProductId);

                    if (vehicleStock == null)
                    {
                        vehicleStock = new VehicleStock
                        {
                            VehicleId = request.VehicleId,
                            ProductId = item.ProductId,
                            CurrentQuantity = item.Quantity,
                            ProductStatus = item.Quantity >= (productInfo.MinThresholdVehicle ?? 0) ? "جيد" : "منخفض"
                        };
                        _context.VehicleStocks.Add(vehicleStock);
                    }
                    else
                    {
                        vehicleStock.CurrentQuantity += item.Quantity;
                        vehicleStock.ProductStatus = vehicleStock.CurrentQuantity >= (productInfo.MinThresholdVehicle ?? 0) ? "جيد" : "منخفض";
                    }

                    // 4. تسجيل حركة المخزن (صرف) - الجزء الجديد
                    var invTransaction = new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        TransactionType = "صرف", // النوع المطلوب
                        Quantity = item.Quantity,
                        BalanceBefore = balanceBeforeMain,
                        BalanceAfter = balanceAfterMain,
                        VehicleId = request.VehicleId, // عشان نعرف الصرف ده راح لانهي عربية
                        CreatedDate = DateTime.Now,
                        Notes = $"تحميل بضاعة للسيارة رقم {request.VehicleId}"
                    };

                    _context.InventoryTransactions.Add(invTransaction);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم تحميل السيارة وتحديث الأرصدة بنجاح" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"حدث خطأ أثناء المعالجة: {ex.Message}");
            }
        }
    }
}
