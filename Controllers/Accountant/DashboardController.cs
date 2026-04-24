using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class DashboardController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }
    [HttpGet("summary")]

    public async Task<IActionResult> GetSummary(int? day, int? week, int? month, int? year)

    {

        // جداول تستخدم عمود اسمه "Date" (القيمة الافتراضية)

        var receiptsQuery = ApplyDateFilter(_context.RevenueReceipts.AsQueryable(), day, week, month, year);

        var deductionsQuery = ApplyDateFilter(_context.Deductions.AsQueryable(), day, week, month, year);

        var expensesQuery = ApplyDateFilter(_context.Expenses.AsQueryable(), day, week, month, year);

        var bonusesQuery = ApplyDateFilter(_context.Bonuses.AsQueryable(), day, week, month, year);



        // جدول الرواتب يستخدم عمود اسمه "PaymentDate"

        var payrollQuery = ApplyDateFilter(_context.Payrolls.AsQueryable(), day, week, month, year, "PaymentDate");



        // حساب الإيرادات

        var totalRevenue = (await receiptsQuery.SumAsync(r => (decimal?)r.Amount) ?? 0)

                         + (await deductionsQuery.SumAsync(d => (decimal?)d.Amount) ?? 0);



        // حساب المصروفات (تشمل الرواتب الآن)

        var totalExpenses = (await expensesQuery.SumAsync(e => (decimal?)e.Amount) ?? 0)

                          + (await bonusesQuery.SumAsync(b => (decimal?)b.Amount) ?? 0)

                          + (await payrollQuery.SumAsync(p => (decimal?)p.BaseSalary) ?? 0);



        return Ok(new

        {

            TotalRevenue = totalRevenue,

            TotalExpenses = totalExpenses,

            NetProfit = totalRevenue - totalExpenses

        });

    }



    // 2. ميثود توزيع المصروفات (الدونات شارت والأكثر إنفاقاً)

    [HttpGet("expenses-analytics")]

    public async Task<IActionResult> GetExpenseAnalytics(int? day, int? week, int? month, int? year)

    {

        var expensesQuery = ApplyDateFilter(_context.Expenses.AsQueryable(), day, week, month, year);

        var bonusesQuery = ApplyDateFilter(_context.Bonuses.AsQueryable(), day, week, month, year);



        // تجميع المصاريف حسب الفئة

        var categoryData = await expensesQuery

            .GroupBy(e => e.Category.CategoryName)

            .Select(g => new { Name = g.Key, Value = g.Sum(x => x.Amount) })

            .ToListAsync();



        // إضافة المكافآت كبند مستقل

        var totalBonuses = await bonusesQuery.SumAsync(b => (decimal?)b.Amount) ?? 0;



        var allData = categoryData.Select(c => new { c.Name, c.Value }).ToList();

        if (totalBonuses > 0) allData.Add(new { Name = "مكافآت موظفين", Value = totalBonuses });



        var grandTotal = allData.Sum(x => x.Value);



        return Ok(new

        {

            Total = grandTotal,

            Details = allData.OrderByDescending(x => x.Value),

            // النسبة المئوية بتتحسب في الفرونت أفضل أو ممكن نزودها هنا

            Percentages = allData.Select(x => new { x.Name, Percent = grandTotal > 0 ? (x.Value / grandTotal) * 100 : 0 })

        });

    }



    // 3. ميثود المركبة الأعلى أداءً (الكارت الأخضر)

    [HttpGet("top-performing-vehicle")]

    public async Task<IActionResult> GetTopVehicle(int? day, int? week, int? month, int? year)

    {

        var receiptsQuery = ApplyDateFilter(_context.RevenueReceipts.AsQueryable(), day, week, month, year);



        var topVehicle = await receiptsQuery

            .GroupBy(r => r.Vehicle.VehicleName)

            .Select(g => new {

                VehicleName = g.Key,

                TotalRevenue = g.Sum(r => r.Amount)

            })

            .OrderByDescending(v => v.TotalRevenue)

            .FirstOrDefaultAsync();



        if (topVehicle == null) return Ok(new { Message = "لا توجد بيانات" });



        return Ok(topVehicle);

    }



    // --- الميثود السحرية للفلترة (Private Helper) ---

    private IQueryable<T> ApplyDateFilter<T>(IQueryable<T> query, int? day, int? week, int? month, int? year, string datePropertyName = "Date") where T : class

    {

        var now = DateTime.Now;

        int targetYear = year ?? now.Year;

        int targetMonth = month ?? now.Month;



        // 1. فلترة باليوم

        if (day.HasValue)

        {

            return query.Where(x => EF.Property<DateTime>(x, datePropertyName).Day == day.Value

                                     && EF.Property<DateTime>(x, datePropertyName).Month == targetMonth

                                     && EF.Property<DateTime>(x, datePropertyName).Year == targetYear);

        }



        // 2. فلترة بالأسبوع (تبسيط للسنة حالياً)

        if (week.HasValue)

        {

            return query.Where(x => EF.Property<DateTime>(x, datePropertyName).Year == targetYear);

        }



        // 3. فلترة بالشهر

        if (month.HasValue)

        {

            return query.Where(x => EF.Property<DateTime>(x, datePropertyName).Month == month.Value

                                     && EF.Property<DateTime>(x, datePropertyName).Year == targetYear);

        }



        // 4. فلترة بالسنة

        if (year.HasValue && !month.HasValue)

        {

            return query.Where(x => EF.Property<DateTime>(x, datePropertyName).Year == year.Value);

        }



        // الديفولت: الشهر الحالي

        return query.Where(x => EF.Property<DateTime>(x, datePropertyName).Month == targetMonth

                                 && EF.Property<DateTime>(x, datePropertyName).Year == targetYear);

    }


































    // 1. الميثود الأساسية للكروت (إيرادات، مصروفات، ربح)
    //[HttpGet("summary")]
    //public async Task<IActionResult> GetSummary(int? day, int? month, int? year)
    //{
    //    var now = DateTime.Now;
    //    int targetYear = year ?? now.Year;
    //    int targetMonth = month ?? now.Month;

    //    // --- فلترة الإيرادات والخصومات ---
    //    var receiptsQuery = _context.RevenueReceipts.AsQueryable();
    //    var deductionsQuery = _context.Deductions.AsQueryable();

    //    if (day.HasValue) {
    //        receiptsQuery = receiptsQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        deductionsQuery = deductionsQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //    } else if (month.HasValue || year.HasValue) {
    //        receiptsQuery = receiptsQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        deductionsQuery = deductionsQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //    } else {
    //        receiptsQuery = receiptsQuery.Where(x => x.Date.Value.Month == now.Month && x.Date.Value.Year == now.Year);
    //        deductionsQuery = deductionsQuery.Where(x => x.Date.Value.Month == now.Month && x.Date.Value.Year == now.Year);
    //    }

    //    // --- فلترة المصروفات والمكافآت والرواتب ---
    //    var expensesQuery = _context.Expenses.AsQueryable();
    //    var bonusesQuery = _context.Bonuses.AsQueryable();
    //    var payrollQuery = _context.Payrolls.AsQueryable();

    //    if (day.HasValue) {
    //        expensesQuery = expensesQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        bonusesQuery = bonusesQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        payrollQuery = payrollQuery.Where(x => x.PaymentDate.Value.Day == day && x.PaymentDate.Value.Month == targetMonth && x.PaymentDate.Value.Year == targetYear);
    //    } else {
    //        expensesQuery = expensesQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        bonusesQuery = bonusesQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        payrollQuery = payrollQuery.Where(x => x.PaymentDate.Value.Month == targetMonth && x.PaymentDate.Value.Year == targetYear);
    //    }

    //    var totalRevenue = (await receiptsQuery.SumAsync(r => (decimal?)r.Amount) ?? 0) + (await deductionsQuery.SumAsync(d => (decimal?)d.Amount) ?? 0);
    //    var totalExpenses = (await expensesQuery.SumAsync(e => (decimal?)e.Amount) ?? 0) + (await bonusesQuery.SumAsync(b => (decimal?)b.Amount) ?? 0) + (await payrollQuery.SumAsync(p => (decimal?)p.FinalAmount) ?? 0);

    //    return Ok(new { TotalRevenue = totalRevenue, TotalExpenses = totalExpenses, NetProfit = totalRevenue - totalExpenses });
    //}

    //// 2. ميثود توزيع المصروفات (التحليل البياني)
    //[HttpGet("expenses-analytics")]
    //public async Task<IActionResult> GetExpenseAnalytics(int? day, int? month, int? year)
    //{
    //    var now = DateTime.Now;
    //    int targetYear = year ?? now.Year;
    //    int targetMonth = month ?? now.Month;

    //    var expensesQuery = _context.Expenses.AsQueryable();
    //    var bonusesQuery = _context.Bonuses.AsQueryable();
    //    var payrollQuery = _context.Payrolls.AsQueryable();

    //    if (day.HasValue) {
    //        expensesQuery = expensesQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        bonusesQuery = bonusesQuery.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        payrollQuery = payrollQuery.Where(x => x.PaymentDate.Value.Day == day && x.PaymentDate.Value.Month == targetMonth && x.PaymentDate.Value.Year == targetYear);
    //    } else {
    //        expensesQuery = expensesQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        bonusesQuery = bonusesQuery.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //        payrollQuery = payrollQuery.Where(x => x.PaymentDate.Value.Month == targetMonth && x.PaymentDate.Value.Year == targetYear);
    //    }

    //    var categoryData = await expensesQuery.GroupBy(e => e.Category.CategoryName).Select(g => new { Name = g.Key, Value = g.Sum(x => x.Amount) }).ToListAsync();
    //    var totalBonuses = await bonusesQuery.SumAsync(b => (decimal?)b.Amount) ?? 0;
    //    var totalPayroll = await payrollQuery.SumAsync(p => (decimal?)p.FinalAmount) ?? 0;

    //    var allData = categoryData.Select(c => new { c.Name, c.Value }).ToList();
    //    if (totalBonuses > 0) allData.Add(new { Name = "مكافآت", Value = totalBonuses });
    //    if (totalPayroll > 0) allData.Add(new { Name = "رواتب موظفين", Value = totalPayroll });

    //    var grandTotal = allData.Sum(x => x.Value);
    //    return Ok(new { Total = grandTotal, Details = allData.OrderByDescending(x => x.Value) });
    //}

    //// 3. ميثود المركبة الأعلى أداءً
    //[HttpGet("top-performing-vehicle")]
    //public async Task<IActionResult> GetTopVehicle(int? day, int? month, int? year)
    //{
    //    var now = DateTime.Now;
    //    int targetYear = year ?? now.Year;
    //    int targetMonth = month ?? now.Month;

    //    var query = _context.RevenueReceipts.AsQueryable();

    //    if (day.HasValue)
    //        query = query.Where(x => x.Date.Value.Day == day && x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);
    //    else
    //        query = query.Where(x => x.Date.Value.Month == targetMonth && x.Date.Value.Year == targetYear);

    //    var topVehicle = await query.GroupBy(r => r.Vehicle.VehicleName)
    //        .Select(g => new { VehicleName = g.Key, TotalRevenue = g.Sum(r => r.Amount) })
    //        .OrderByDescending(v => v.TotalRevenue).FirstOrDefaultAsync();

    //    return Ok(topVehicle ?? (object)new { Message = "لا توجد بيانات" });
    //}
}