using bareeq.Data;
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
            var query = _context.InventoryTransactions
                .Include(t => t.Product)
                .Include(t => t.Vehicle)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(t =>
                    t.Product.ProductName.Contains(searchTerm) ||
                    t.Notes.Contains(searchTerm) ||
                    t.TransactionId.ToString().Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(type) && type != "الكل")
            {
                if (type == "وارد")
                {
                    query = query.Where(t => t.TransactionType == "تزويد" || t.TransactionType == "مرتجع");
                }
                else if (type == "منصرف")
                {
                    query = query.Where(t => t.TransactionType == "صرف لسيارة" || t.TransactionType == "هالك");
                }
                else
                {
                    query = query.Where(t => t.TransactionType == type);
                }
            }

            if (fromDate.HasValue)
            {
                query = query.Where(t => t.CreatedDate >= fromDate.Value);
            }
            if (toDate.HasValue)
            {
                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(t => t.CreatedDate <= endOfDay);
            }

            var result = query
                .OrderByDescending(t => t.CreatedDate)
                .Select(t => new {
                    t.TransactionId,
                    t.CreatedDate,
                    t.TransactionType,
                    ProductName = t.Product.ProductName,
                    ProductCode = t.Product.Barcode,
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