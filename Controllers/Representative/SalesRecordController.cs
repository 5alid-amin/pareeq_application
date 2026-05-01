using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Representative
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalesRecordController : ControllerBase
    {
        private readonly ApplicationDbContext _context; // استبدله باسم الـ Context عندك

        public SalesRecordController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. ميثود لجلب الأصناف المتاحة في عربة معينة
        [HttpGet("inventory/{vehicleId}")]
        public async Task<ActionResult<IEnumerable<VehicleInventoryDto>>> GetVehicleInventory(int vehicleId)
        {
            var inventory = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId && vs.CurrentQuantity > 0)
                .Select(vs => new VehicleInventoryDto
                {
                    ProductId = vs.ProductId,
                    ProductName = vs.Product.ProductName,
                    CurrentQuantity = vs.CurrentQuantity ?? 0,
                    UnitPrice = vs.Product.SalePrice ?? 0 // السعر الافتراضي من جدول المنتجات
                })
                .ToListAsync();

            return Ok(inventory);
        }

        // 2. ميثود إنشاء الفاتورة وتحديث المخزون
        [HttpPost("create")]
        public async Task<IActionResult> CreateInvoice([FromBody] InvoiceCreateDto dto)
        {
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest("السلة فارغة.");

            // البحث عن المندوب المرتبط بهذه العربة حالياً
            var representative = await _context.Employees
                .FirstOrDefaultAsync(e => e.CurrentVehicle == dto.VehicleId);

            if (representative == null)
                return BadRequest("لا يوجد مندوب مسجل على هذه المركبة حالياً.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var invoice = new Invoice
                {
                    VehicleId = dto.VehicleId,
                    RepId = representative.EmployeeId, // تم جلب المعرف بناءً على العربة
                    InvoiceDate = DateTime.Now,
                    PaymentMethod = dto.PaymentMethod,
                    InvoiceItems = new List<InvoiceItem>(),
                    TotalAmount = 0
                };

                decimal total = 0;

                foreach (var itemDto in dto.Items)
                {
                    // التأكد من وجود المنتج في مخزون العربة
                    var stock = await _context.VehicleStocks
                        .Include(s => s.Product)
                        .FirstOrDefaultAsync(s => s.VehicleId == dto.VehicleId && s.ProductId == itemDto.ProductId);

                    if (stock == null || stock.CurrentQuantity < itemDto.Quantity)
                    {
                        return BadRequest($"الكمية المطلوبة من {stock?.Product?.ProductName ?? "المنتج"} غير متوفرة في العربة.");
                    }

                    // حساب السعر (يفضل جلب السعر من جدول المنتجات الأصلي لضمان الدقة)
                    decimal unitPrice = stock.Product.SalePrice ?? 0;
                    decimal subTotal = unitPrice * itemDto.Quantity;

                    // إضافة الصنف للفاتورة
                    invoice.InvoiceItems.Add(new InvoiceItem
                    {
                        ProductId = itemDto.ProductId,
                        Quantity = itemDto.Quantity,
                        UnitPrice = unitPrice,
                        SubTotal = subTotal
                    });

                    // خصم الكمية من مخزون العربة (VehicleStock)
                    stock.CurrentQuantity -= itemDto.Quantity;

                    total += subTotal;
                }

                invoice.TotalAmount = total;
                _context.Invoices.Add(invoice);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { Message = "تم تسجيل الفاتورة بنجاح", InvoiceId = invoice.InvoiceId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"خطأ داخلي: {ex.Message}");
            }
        }
    }
}