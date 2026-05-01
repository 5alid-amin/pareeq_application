using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryTransactionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InventoryTransactionsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("GetTransactionsHistory")]
        public IActionResult GetTransactionsHistory(
            [FromQuery] string? searchTerm,
            [FromQuery] string? type,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            // 1. نبدأ بـ IQueryable عشان الفلترة تتم في الـ Database
            var query = _context.InventoryTransactions
                .Include(t => t.Product)
                .Include(t => t.Vehicle)
                .AsQueryable();

            // 2. فلترة بكلمة البحث (رقم الحركة، اسم المنتج، أو الملاحظات)
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(t =>
                    t.Product.ProductName.Contains(searchTerm) ||
                    t.Notes.Contains(searchTerm) ||
                    t.TransactionId.ToString().Contains(searchTerm));
            }

            // 3. فلترة بنوع الحركة (ضبط المسميات لتطابق الفرونت إند)
            if (!string.IsNullOrEmpty(type) && type != "الكل")
            {
                if (type == "وارد")
                {
                    // لو اليوزر اختار "كل الحركات الواردة"
                    query = query.Where(t => t.TransactionType == "تزويد" || t.TransactionType == "مرتجع");
                }
                else if (type == "منصرف")
                {
                    // لو اليوزر اختار "كل الحركات المنصرفة"
                    query = query.Where(t => t.TransactionType == "صرف لسيارة" || t.TransactionType == "هالك");
                }
                else
                {
                    // لو اختار نوع محدد (تزويد، مرتجع، هالك، إلخ)
                    query = query.Where(t => t.TransactionType == type);
                }
            }

            // 4. فلترة بالتاريخ (من - إلى)
            if (fromDate.HasValue)
            {
                query = query.Where(t => t.CreatedDate >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                // بنضيف يوم عشان يشمل تاريخ اليوم المختار لنهاية اليوم
                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(t => t.CreatedDate <= endOfDay);
            }

            // 5. التنفيذ والترتيب النهائي
            var result = query
                .OrderByDescending(t => t.CreatedDate)
                .Select(t => new {
                    t.TransactionId,
                    t.CreatedDate,
                    t.TransactionType,
                    ProductName = t.Product.ProductName,
                    ProductCode = t.Product.Barcode, // PRD-001
                    t.Quantity,
                    t.BalanceBefore,
                    t.BalanceAfter,
                    Reference = t.Vehicle != null ? t.Vehicle.VehicleName : "مخزن رئيسي",
                    t.Notes
                })
                .ToList();

            return Ok(result);
        }
    }
}