using bareeq.Models;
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

        // 1. ميثود عرض مخزون المركبة للمندوب
        [HttpGet("inventory/{vehicleId}")]
        public async Task<ActionResult<IEnumerable<VehicleStockResponseDTO>>> GetVehicleInventory(int vehicleId)
        {
            var inventory = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId)
                .Include(vs => vs.Product) // عشان نجيب اسم المنتج والحد الأدنى
                .Select(vs => new VehicleStockResponseDTO
                {
                    ProductId = vs.ProductId,
                    ProductName = vs.Product.ProductName,
                    CurrentQuantity = vs.CurrentQuantity ?? 0,
                    MinThresholdVehicle = vs.Product.MinThresholdVehicle ?? 0, // من صورة Product.cs
                    SalePrice = vs.Product.SalePrice ?? 0
                })
                .ToListAsync();

            if (inventory == null) return NotFound("لا يوجد مخزون لهذه المركبة");

            return Ok(inventory);
        }

        // 2. ميثود إنشاء طلب تعبئة (Refill Request)
        [HttpPost("refill-request")]
        public async Task<IActionResult> CreateRefillRequest([FromBody] CreateRefillRequestDTO dto)
        {
            // 1. البحث عن الموظف اللي شغال "مندوب" ومعاه نفس رقم العربية دلوقتي
            // بناءً على صورة جدول Employees (image_839626.png)
            var representative = await _context.Employees
                .FirstOrDefaultAsync(e => e.CurrentVehicle == dto.VehicleId && e.JobTitle == "مندوب");

            if (representative == null)
            {
                return BadRequest("لم يتم العثور على مندوب معين لهذه المركبة حالياً.");
            }

            // 2. نجيب الكمية الحالية في مخزون المركبة عشان نسجلها في الطلب
            var currentStock = await _context.VehicleStocks
                .FirstOrDefaultAsync(vs => vs.VehicleId == dto.VehicleId && vs.ProductId == dto.ProductId);

            // 3. إنشاء سجل طلب التعبئة الجديد باستخدام بيانات المندوب الحقيقية
            var refillRequest = new RefillRequest
            {
                ProductId = dto.ProductId,
                VehicleId = dto.VehicleId,
                RepId = representative.EmployeeId, // تم جلب الرقم تلقائياً من الاستعلام أعلاه
                RequestedQuantity = dto.RequestedQuantity,
                CurrentQuantityInVehicle = currentStock?.CurrentQuantity ?? 0,
                RequestDate = DateTime.Now,
                Status = 0 // تعني قيد الانتظار مثلاً
            };

            _context.RefillRequests.Add(refillRequest);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "تم إرسال الطلب بنجاح",
                repName = representative.FullName // اختياري: نرجع اسم المندوب للتأكيد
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
                .Where(r => r.VehicleId == vehicleId && r.Status == 0) // الحالة معلقة فقط
                .OrderByDescending(r => r.RequestDate) // الأحدث فوق
                .Select(r => new PendingRequestDto
                {
                    RequestId = r.RequestId,
                    ProductName = r.Product.ProductName, // بنجيب الاسم من جدول الـ Product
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
            // 1. البحث عن الطلب في الداتابيز
            var request = await _context.RefillRequests.FindAsync(id);

            if (request == null)
            {
                return NotFound(new { message = "الطلب غير موجود" });
            }

            // 2. التأكد إن الحالة لسه معلقة (0) عشان نمنع التلاعب
            if (request.Status != 0)
            {
                return BadRequest(new { message = "لا يمكن تعديل طلب تم اتخاذ إجراء فيه (مقبول أو مرفوض)" });
            }

            // 3. تحديث البيانات
            request.ProductId = updateDto.ProductId;
            request.RequestedQuantity = updateDto.RequestedQuantity;
            request.RequestDate = DateTime.Now; // اختياري: لو عايز تحديث وقت التعديل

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
