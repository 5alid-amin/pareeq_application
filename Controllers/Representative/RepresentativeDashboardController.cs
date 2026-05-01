using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace bareeq.Controllers.Representative
{
    [Route("api/[controller]")]
    [ApiController]
    public class RepresentativeDashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RepresentativeDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("{vehicleId}")]
        public async Task<ActionResult<RepresentativeDashboardDto>> GetDashboardData(int vehicleId)
        {
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            var lastWeek = today.AddDays(-6); // آخر 7 أيام شاملة اليوم

            // 1. جلب بيانات المركبة والمندوب المرتبط بها
            var vehicle = await _context.Vehicles
                .Include(v => v.Employees)
                .FirstOrDefaultAsync(v => v.VehicleId == vehicleId);

            if (vehicle == null) return NotFound("المركبة غير موجودة");

            // 2. حساب مبيعات اليوم وعدد الفواتير
            var todayInvoices = await _context.Invoices
                .Where(i => i.VehicleId == vehicleId && i.InvoiceDate >= today)
                .ToListAsync();

            var todaySales = todayInvoices.Sum(i => i.TotalAmount ?? 0);
            var todayCount = todayInvoices.Count;

            // 3. حساب نسبة النمو (مقارنة بالأمس)
            var yesterdaySales = await _context.Invoices
                .Where(i => i.VehicleId == vehicleId && i.InvoiceDate >= yesterday && i.InvoiceDate < today)
                .SumAsync(i => i.TotalAmount ?? 0);

            double growth = 0;
            if (yesterdaySales > 0)
            {
                growth = (double)((todaySales - yesterdaySales) / yesterdaySales) * 100;
            }

            // 4. إجمالي القطع في المركبة (من جدول المخزون)
            var totalItems = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId)
                .SumAsync(vs => vs.CurrentQuantity ?? 0);

            // 5. بيانات الرسم البياني لآخر 7 أيام
            var chartData = await _context.Invoices
                .Where(i => i.VehicleId == vehicleId && i.InvoiceDate >= lastWeek)
                .GroupBy(i => i.InvoiceDate.Value.Date)
                .Select(g => new ChartDataPoint
                {
                    // تحويل التاريخ لاسم اليوم بالعربي
                    Day = g.Key.ToString("dddd", new CultureInfo("ar-EG")),
                    Amount = g.Sum(i => i.TotalAmount ?? 0)
                })
                .ToListAsync();

            // ملء الـ DTO النهائي
            var dashboard = new RepresentativeDashboardDto
            {
                RepresentativeName = vehicle.Employees.FirstOrDefault()?.FullName ?? "غير محدد",
                VehicleName = vehicle.VehicleName ?? "N/A",
                PlateNumber = vehicle.PlateNumber ?? "N/A",
                TodaySales = todaySales,
                TodayInvoicesCount = todayCount,
                TotalItemsInVehicle = totalItems,
                SalesGrowthPercentage = Math.Round(growth, 2),
                SalesChart = chartData
            };

            return Ok(dashboard);
        }
    }
}
