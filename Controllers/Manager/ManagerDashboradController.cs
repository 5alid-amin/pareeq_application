using bareeq.DTOs.Manager;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Manager
{
    [ApiController]
    [Route("api/manager/[controller]")]
    public class ManagerDashboradController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ManagerDashboradController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard-summary")]
        public async Task<ActionResult<DashboardSummaryDto>> GetSummary([FromQuery] string timeframe = "Today")
        {
            var startDate = GetStartDate(timeframe);

            var invoices = await _context.Invoices
     .Where(i => i.InvoiceDate >= startDate)
     .Select(i => new {
         // نضمن إننا بنتعامل مع الـ Null هنا قبل ما الداتا تخرج من الـ SQL
         TotalAmount = i.TotalAmount ?? 0m,
         Items = i.InvoiceItems.Select(ii => new {
             ii.Quantity,
             ii.UnitPrice,
             PurchasePrice = ii.Product.PurchasePrice ?? 0m
         })
     })
     .AsNoTracking()
     .ToListAsync();

            // نعدل الحسابات تحتها لتناسب الشكل الجديد
            var totalSales = invoices.Sum(i => i.TotalAmount);
            var netProfit = invoices.SelectMany(i => i.Items)
                                    .Sum(ii => (ii.UnitPrice - ii.PurchasePrice) * ii.Quantity);

            var summary = new DashboardSummaryDto
            {
                TotalVans = await _context.Vehicles.CountAsync(),
                ActiveVans = await _context.Vehicles.CountAsync(v => v.Status == "نشطة"),
                TotalSales = totalSales,
                NetProfit = netProfit,
                StatusDistribution = await _context.Vehicles
                .Select(v => new { Status = v.Status ?? "غير محدد" }) // اسحب الحالة الأول مع معالجة الـ Null
                .GroupBy(v => v.Status)
                .Select(g => new StatusCountDto
                {
                    Label = g.Key,
                    Count = g.Count()
                }).ToListAsync(),
            };

            return Ok(summary);
        }

        [HttpGet("sales-chart")]
        public async Task<ActionResult<IEnumerable<ChartDataDto>>> GetChartData([FromQuery] string mode = "daily")
        {
            var startDate = mode == "daily" ? DateTime.Today.AddDays(-6) : new DateTime(DateTime.Today.Year, 1, 1);

            // سحب البيانات المطلوبة فقط للرسم البياني لتجنب مشاكل الـ Null Mapping
            var invoicesData = await _context.Invoices
                .Where(i => i.InvoiceDate >= startDate)
                .Select(i => new
                {
                    Date = i.InvoiceDate,
                    TotalAmount = i.TotalAmount ?? 0m,
                    Profit = i.InvoiceItems.Sum(ii => (ii.UnitPrice - (ii.Product.PurchasePrice ?? 0m)) * ii.Quantity)
                })
                .AsNoTracking()
                .ToListAsync();

            // التجميع والتحويل لـ DTO في الـ Memory
            var groupedData = invoicesData
                .GroupBy(i => mode == "daily" ? i.Date?.ToString("dddd") : i.Date?.ToString("MMMM"))
                .Select(g => new ChartDataDto
                {
                    Label = g.Key ?? "غير محدد",
                    Sales = g.Sum(i => i.TotalAmount),
                    Profit = g.Sum(i => i.Profit)
                });

            return Ok(groupedData);
        }
        [HttpGet("top-vans")]
        public async Task<ActionResult<IEnumerable<TopVanDto>>> GetTopVans([FromQuery] int count = 4)
        {
            var topVans = await _context.Vehicles
                .AsNoTracking() // الأفضل تحطها في الأول عشان تحسن الأداء في الاستعلام
                .Select(v => new TopVanDto
                {
                    VehicleId = v.VehicleId,
                    VehicleName = v.VehicleName,
                    // التعديل هنا: بنفلتر الموظفين الأول ونجيب اللي وظيفته مندوب
                    DriverName = v.Employees
                        .Where(e => e.JobTitle == "مندوب")
                        .Select(e => e.FullName)
                        .FirstOrDefault() ?? "بدون مندوب",

                    TotalSales = v.Invoices.Sum(i => i.TotalAmount ?? 0),
                    TripsCount = v.Invoices.Count(),

                    // حساب الكفاءة: لو عايز تحسبها مثلاً مبيعات لكل رحلة
                    Efficiency = v.Invoices.Any()
                        ? (int)((v.Invoices.Sum(i => i.TotalAmount ?? 0) / (v.Invoices.Count() * 1000)) * 100) // مثال: نسبة مئوية من تارجت 1000 لكل رحلة
                        : 0
                })
                .OrderByDescending(v => v.TotalSales)
                .Take(count)
                .ToListAsync();

            return Ok(topVans);
        }

        private DateTime GetStartDate(string timeframe)
        {
            return timeframe switch
            {
                "اليوم" => DateTime.Today,
                "الأسبوع" => DateTime.Today.AddDays(-7),
                "الشهر" => DateTime.Today.AddMonths(-1),
                "السنة" => DateTime.Today.AddYears(-1),
                _ => DateTime.Today
            };
        }
    }
}