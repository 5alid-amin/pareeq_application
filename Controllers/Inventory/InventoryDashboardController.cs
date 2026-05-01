using bareeq.DTOs.Inventory;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryDashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InventoryDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("stats")]
        public async Task<ActionResult<DashboardDto>> GetDashboardStats()
        {
            // 1. حسابات الكروت العلوية (Summary Cards)
            var totalProducts = await _context.Products.CountAsync();

            var stockStats = await _context.MainStocks
                .Include(s => s.Product)
                .Select(s => new {
                    s.CurrentQuantity,
                    Value = (s.CurrentQuantity ?? 0) * (s.Product.PurchasePrice ?? 0),
                    IsLow = (s.CurrentQuantity ?? 0) <= s.Product.MinThresholdMainStock
                }).ToListAsync();

            var summary = new SummaryCardsDto
            {
                TotalProducts = totalProducts,
                TotalUnits = stockStats.Sum(s => s.CurrentQuantity ?? 0),
                TotalCapitalValue = stockStats.Sum(s => s.Value),
                LowStockItemsCount = stockStats.Count(s => s.IsLow),
                PendingRefillRequests = await _context.RefillRequests.CountAsync(r => r.Status == 1) // افترضنا 1 يعني Pending
            };

            // 2. تنبيهات المخزون المنخفض (Low Stock Alerts)
            // اللوجيك: بنجيب الأصناف اللي خبطت في الـ Threshold
            var lowStockAlerts = await _context.MainStocks
                .Include(s => s.Product)
                .Where(s => s.CurrentQuantity <= s.Product.MinThresholdMainStock)
                .Select(s => new LowStockAlertDto
                {
                    ProductName = s.Product.ProductName,
                    CurrentQuantity = s.CurrentQuantity ?? 0,
                    MinThreshold = s.Product.MinThresholdMainStock ?? 0,
                    // النسبة المئوية للـ Progress Bar (أقصى حاجة 100%)
                    Percentage = s.Product.MinThresholdMainStock > 0
                        ? Math.Min(100, (double)(s.CurrentQuantity ?? 0) * 100 / s.Product.MinThresholdMainStock ?? 0)
                        : 0
                }).ToListAsync();

            // 3. المنتجات الأكثر طلباً (أسبوعياً)
            // اللوجيك: بنشوف حركات الصرف (InventoryTransaction) لآخر 7 أيام
            var lastWeek = DateTime.Now.AddDays(-7);
            var mostRequested = await _context.InventoryTransactions
                .Where(t => t.CreatedDate >= lastWeek && t.TransactionType == "صرف") // حسب الـ Business Logic بتاعك
                .GroupBy(t => t.Product.ProductName)
                .Select(g => new MostRequestedProductDto
                {
                    ProductName = g.Key,
                    RequestCount = g.Count(),
                    StatusTag = "منتج عالي الحركة"
                })
                .OrderByDescending(x => x.RequestCount)
                .Take(4) // أول 4 منتجات كما في الصورة
                .ToListAsync();

            // تجميع كل البيانات في الـ DTO النهائي
            var dashboardData = new DashboardDto
            {
                SummaryCards = summary,
                LowStockAlerts = lowStockAlerts,
                MostRequestedProducts = mostRequested
            };

            return Ok(dashboardData);
        }
    }
}
