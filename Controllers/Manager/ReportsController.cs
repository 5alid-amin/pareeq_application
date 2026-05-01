using bareeq.DTOs.Manager;
using bareeq.Models;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Manager
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet("sales-summary")]
        public async Task<ActionResult> GetSalesSummary(string timeFilter = "week", DateTime? dateFrom = null, DateTime? dateTo = null)
        {
            // 1. تحديد النطاق الزمني
            DateTime start = dateFrom ?? GetStartDate(timeFilter);
            DateTime end = dateTo ?? DateTime.Now;

            try
            {
                // 2. استعلام الفواتير مع تأمين الحقول التي قد تكون Null
                var invoicesQuery = _context.Invoices
                    .Where(i => i.InvoiceDate >= start && i.InvoiceDate <= end);

                // حساب إجمالي الإيرادات بأمان
                var totalRevenue = await invoicesQuery
                    .Select(i => (decimal?)i.TotalAmount)
                    .SumAsync() ?? 0;

                // 3. حساب المصاريف والرواتب والحوافز مع تأمين الـ Null
                var expenses = await _context.Expenses
                    .Where(e => e.Date >= start && e.Date <= end)
                    .Select(e => (decimal?)e.Amount)
                    .SumAsync() ?? 0;

                var bonuses = await _context.Bonuses
                    .Where(b => b.Date >= start && b.Date <= end)
                    .Select(b => (decimal?)b.Amount)
                    .SumAsync() ?? 0;

                var payrolls = await _context.Payrolls
                    .Where(p => p.PaymentDate >= start && p.PaymentDate <= end)
                    .Select(p => (decimal?)p.FinalAmount)
                    .SumAsync() ?? 0;

                decimal totalLoss = expenses + bonuses + payrolls;

                // 4. حساب أداء السيارات (تأمين السطر 29 والـ GroupBy)
                var vanSales = await invoicesQuery
                    .Where(i => i.VehicleId != null) // تأمين: تجاهل أي فاتورة ليس لها رقم سيارة
                    .GroupBy(i => i.VehicleId)
                    .Select(g => new
                    {
                        // استخدام .Value مع التأكد من وجود قيمة لتجنب SqlNullValueException
                        VanId = g.Key.ToString(),
                        RepresentativeName = _context.Vehicles
                            .Where(v => v.VehicleId == g.Key)
                            .Select(v => v.VehicleName)
                            .FirstOrDefault() ?? "غير معروف",
                        TotalSalesToday = g.Sum(i => (decimal?)i.TotalAmount) ?? 0,
                        Percentage = totalRevenue > 0
                            ? (double)((g.Sum(i => (decimal?)i.TotalAmount) ?? 0) / totalRevenue * 100)
                            : 0
                    })
                    .ToListAsync();

                // 5. تجهيز بيانات الرسم البياني
                var chartData = new List<object>
        {
            new {
                Label = "الفترة المحددة",
                Revenue = totalRevenue,
                Loss = totalLoss,
                Profit = totalRevenue - totalLoss
            }
        };

                // 6. إرجاع النتيجة النهائية
                return Ok(new
                {
                    TotalSales = totalRevenue,
                    ChartData = chartData,
                    VanSales = vanSales
                });
            }
            catch (Exception ex)
            {
                // في حال حدوث خطأ غير متوقع يتم إرجاع تفاصيل الخطأ للتشخيص
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("inventory-summary")]
        public async Task<ActionResult<InventoryReportDto>> GetInventorySummary()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.MainStock)
                .Select(p => new ProductRowDto
                {
                    Id = p.ProductId,
                    Name = p.ProductName,
                    Category = p.Category.CategoryName,
                    Quantity = p.MainStock.CurrentQuantity ?? 0,
                    SellingPrice = p.SalePrice ?? 0,
                    Barcode = p.Barcode,
                    MinQuantity = p.MinThresholdMainStock ?? 0
                }).ToListAsync();

            var categoryCounts = products
                .GroupBy(p => p.Category)
                .Select(g => new CategoryPieDto
                {
                    Name = g.Key,
                    Value = Math.Round((double)g.Count() / products.Count * 100, 1)
                }).ToList();

            return Ok(new InventoryReportDto
            {
                CategoryData = categoryCounts,
                Products = products
            });
        }

        private DateTime GetStartDate(string filter)
        {
            return filter switch
            {
                "today" => DateTime.Today,
                "week" => DateTime.Today.AddDays(-7),
                "month" => DateTime.Today.AddMonths(-1),
                "year" => DateTime.Today.AddYears(-1),
                _ => DateTime.Today.AddDays(-7),
            };
        }
    }
}