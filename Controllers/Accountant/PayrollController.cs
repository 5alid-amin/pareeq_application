using bareeq.DTOs.Accountant;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

namespace Bareeq.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PayrollController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PayrollController(ApplicationDbContext context)
        {
            _context = context;
        }

        //// 1. جلب ملخص الشهر (الكروت)
        //[HttpGet("summary")]
        //public async Task<ActionResult<PayrollSummaryDto>> GetSummary(int? month, int? year,int? day, int? weak)
        //{
        //    // 1. بنجهز الـ Queries كـ IQueryable من غير تنفيذ فوري
        //    var bonusesQuery = _context.Bonuses.AsQueryable();
        //    var deductionsQuery = _context.Deductions.AsQueryable();
        //    var loansQuery = _context.Loans.AsQueryable();
        //    var payrollsQuery = _context.Payrolls.AsQueryable();

        //    // 2. بنضيف فلتر التاريخ "فقط" لو المستخدم بعت الشهر والسنة
        //    if (month.HasValue && year.HasValue)
        //    {
        //        bonusesQuery = bonusesQuery.Where(b => b.Date.Value.Month == month && b.Date.Value.Year == year);
        //        deductionsQuery = deductionsQuery.Where(d => d.Date.Value.Month == month && d.Date.Value.Year == year);
        //        loansQuery = loansQuery.Where(l => l.Date.Value.Month == month && l.Date.Value.Year == year);
        //        payrollsQuery = payrollsQuery.Where(p => p.PaymentDate.Value.Month == month && p.PaymentDate.Value.Year == year);
        //    }

        //    // 3. التنفيذ الفوري (Execution) وحساب المجاميع
        //    var bonuses = await bonusesQuery.SumAsync(b => (decimal?)b.Amount) ?? 0m;
        //    var deductions = await deductionsQuery.SumAsync(d => (decimal?)d.Amount) ?? 0m;
        //    var loans = await loansQuery.SumAsync(l => (decimal?)l.Amount) ?? 0m;

        //    // حساب الصافي النهائي
        //    // ملاحظة: الـ FinalAmount غالباً بيكون شامل المرتب الأساسي في سجلات الرواتب
        //    var totalFinalPayrolls = await payrollsQuery.SumAsync(p => (decimal?)p.FinalAmount) ?? 0m;

        //    // الحسبة دي بتعتمد على نظامك المحاسبي في "بريق" 
        //    // لو الـ Payrolls متسجلة بالصافي، يبقى نجمع عليها المكافآت ونطرح الخصومات والسلف
        //    var totalNet = totalFinalPayrolls - deductions - loans + bonuses;

        //    return Ok(new PayrollSummaryDto(totalNet, bonuses, deductions, loans));
        //}


        //[HttpGet("monthly-report")]
        //public async Task<ActionResult<IEnumerable<MonthlyEmployeeReportDto>>> GetMonthlyReport(int? month, int? year, string? search)
        //{
        //    var payrollQuery = _context.Payrolls.AsQueryable();

        //    // 1. فلترة التاريخ 
        //    if (month.HasValue && year.HasValue)
        //    {
        //        var startDate = new DateTime(year.Value, month.Value, 1);
        //        var endDate = startDate.AddMonths(1).AddDays(-1);
        //        payrollQuery = payrollQuery.Where(p => p.PaymentDate >= startDate && p.PaymentDate <= endDate);
        //    }
        //    if (!string.IsNullOrEmpty(search))
        //    {
        //        payrollQuery = payrollQuery.Where(p =>
        //            p.Employee.FullName.Contains(search)
        //        );
        //    }


        //    var report = await payrollQuery
        //    .Select(p => new {
        //        p.EmployeeId,
        //        EmployeeName = p.Employee != null ? p.Employee.FullName : "Unknown",
        //        BaseSalary = p.BaseSalary ?? 0,

        //        //  بنجمع المكافآت اللي نزلت للموظف ده من يوم ما بدأ
        //        TotalBonuses = _context.Bonuses
        //            .Where(b => b.EmployeeId == p.EmployeeId)
        //            .Sum(b => (decimal?)b.Amount) ?? 0,

        //        // مجموع كل الخصومات التاريخية للموظف
        //        TotalDeductions = _context.Deductions
        //            .Where(d => d.EmployeeId == p.EmployeeId)
        //            .Sum(d => (decimal?)d.Amount) ?? 0,

        //        // مجموع كل السلف اللي لسه مسددهاش (أو كلها حسب منطقك)
        //        TotalLoans = _context.Loans
        //            .Where(l => l.EmployeeId == p.EmployeeId)
        //            .Sum(l => (decimal?)l.Amount) ?? 0,

        //        p.PaymentDate
        //    })
        //    .ToListAsync();

        //    // 3. تحويل الداتا للـ DTO النهائي وحساب الصافي
        //    var finalResult = report.Select(r => new MonthlyEmployeeReportDto(
        //        r.EmployeeId,
        //        r.EmployeeName,
        //        r.BaseSalary,
        //        r.TotalBonuses,
        //        r.TotalDeductions,
        //        r.TotalLoans,
        //        (r.BaseSalary + r.TotalBonuses - r.TotalDeductions - r.TotalLoans), // NetSalary
        //        r.PaymentDate.HasValue ? r.PaymentDate.Value.ToString("yyyy-MM-dd") : "N/A" // تحويل التاريخ لـ string
        //    )).ToList();

        //    return Ok(finalResult);
        //}

        //// 3. تفاصيل المكافآت
        //[HttpGet("details/bonuses")]
        //public async Task<IActionResult> GetBonuses(int? month, int? year, string? search)
        //{
        //    var payrollQuery = _context.Bonuses.AsQueryable();

        //    if (month.HasValue && year.HasValue)
        //    {
        //        var startDate = new DateTime(year.Value, month.Value, 1);
        //        var endDate = startDate.AddMonths(1).AddDays(-1);
        //        payrollQuery = payrollQuery.Where(p => p.Date >= startDate && p.Date <= endDate);
        //    }
        //    if (!string.IsNullOrEmpty(search))
        //    {
        //        payrollQuery = payrollQuery.Where(p =>
        //            p.Employee.FullName.Contains(search) ||
        //            (p.Notes != null && p.Notes.Contains(search))
        //        );
        //    }
        //    var data = await payrollQuery
        //        .Include(b => b.Employee)
        //        .Select(b => new PayrollDetailDto(b.Employee.FullName, b.Amount, b.Date.Value, b.Notes))
        //        .ToListAsync();
        //    return Ok(data);
        //}

        //// 4. تفاصيل الخصومات
        //[HttpGet("details/deductions")]
        //public async Task<IActionResult> GetDeductions(int? month, int? year, string? search)
        //{
        //    var payrollQuery = _context.Deductions.AsQueryable();

        //    if (month.HasValue && year.HasValue)
        //    {
        //        var startDate = new DateTime(year.Value, month.Value, 1);
        //        var endDate = startDate.AddMonths(1).AddDays(-1);
        //        payrollQuery = payrollQuery.Where(p => p.Date >= startDate && p.Date <= endDate);
        //    }
        //    if (!string.IsNullOrEmpty(search))
        //    {
        //        payrollQuery = payrollQuery.Where(p =>
        //            p.Employee.FullName.Contains(search) ||
        //            (p.Notes != null && p.Notes.Contains(search))
        //        );
        //    }

        //    var data = await payrollQuery
        //        .Select(d => new PayrollDetailDto(d.Employee.FullName, d.Amount, d.Date.Value, d.Notes))
        //        .ToListAsync();
        //    return Ok(data);
        //}

        //// 5. تفاصيل السلف
        //[HttpGet("details/loans")]
        //public async Task<IActionResult> GetLoans(int? month, int? year, String? search)
        //{
        //    var payrollQuery = _context.Loans.AsQueryable();

        //    if (month.HasValue && year.HasValue)
        //    {
        //        var startDate = new DateTime(year.Value, month.Value, 1);
        //        var endDate = startDate.AddMonths(1).AddDays(-1);
        //        payrollQuery = payrollQuery.Where(p => p.Date >= startDate && p.Date <= endDate);
        //    }
        //    if (!string.IsNullOrEmpty(search))
        //    {
        //        payrollQuery = payrollQuery.Where(p =>
        //            p.Employee.FullName.Contains(search) ||
        //            (p.Notes != null && p.Notes.Contains(search))
        //        );
        //    }
        //    var data = await payrollQuery
        //        .Select(l => new PayrollDetailDto(l.Employee.FullName, l.Amount, l.Date.Value, l.Notes))
        //        .ToListAsync();
        //    return Ok(data);
        //}
        // 2. تقرير الرواتب (التاب الأول)
        [HttpGet("monthly-report")]
        public async Task<ActionResult> GetMonthlyReport(int? month, int? year, string? search)
        {
            var query = _context.Payrolls.Include(p => p.Employee).AsQueryable();

            if (month.HasValue && year.HasValue)
            {
                query = query.Where(p => p.PaymentDate.Value.Month == month && p.PaymentDate.Value.Year == year);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Employee.FullName.Contains(search));
            }

            var reportData = await query.ToListAsync();

            var finalResult = reportData.Select(p => {
                // حسابات الشهر الحالي للموظف
                var mBonuses = _context.Bonuses.Where(b => b.EmployeeId == p.EmployeeId && b.Date.Value.Month == month && b.Date.Value.Year == year).Sum(b => (decimal?)b.Amount) ?? 0;
                var mDeductions = _context.Deductions.Where(d => d.EmployeeId == p.EmployeeId && d.Date.Value.Month == month && d.Date.Value.Year == year).Sum(d => (decimal?)d.Amount) ?? 0;
                var mLoans = _context.Loans.Where(l => l.EmployeeId == p.EmployeeId && l.Date.Value.Month == month && l.Date.Value.Year == year).Sum(l => (decimal?)l.Amount) ?? 0;

                // الصافي = (الأساسي + المكافآت) - (الخصومات + السلف)
                var calculatedNet = (p.BaseSalary ?? 0) + mBonuses - mDeductions - mLoans;

                return new MonthlyEmployeeReportDto(
                    p.EmployeeId,
                    p.Employee?.FullName ?? "Unknown",
                    p.BaseSalary ?? 0,
                    mBonuses,
                    mDeductions,
                    mLoans,
                    calculatedNet,
                    p.PaymentDate.Value.ToString("yyyy-MM-dd")
                );
            }).ToList();

            // التعديل الجوهري: نجمع الصافي الفعلي لكل الموظفين المعروضين
            var totalNetSum = finalResult.Sum(x => x.NetSalary);

            return Ok(new
            {
                items = finalResult,
                total = totalNetSum
            });
        }

        // 3. تفاصيل المكافآت (التاب الثاني)
        [HttpGet("details/bonuses")]
        public async Task<IActionResult> GetBonuses(int? month, int? year, string? search)
        {
            var query = _context.Bonuses.Include(b => b.Employee).AsQueryable();

            if (month.HasValue && year.HasValue)
                query = query.Where(p => p.Date.Value.Month == month && p.Date.Value.Year == year);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Employee.FullName.Contains(search) || p.Notes.Contains(search));

            var items = await query.Select(b => new PayrollDetailDto(b.Employee.FullName, b.Amount, b.Date.Value, b.Notes)).ToListAsync();
            var total = items.Sum(x => x.Amount);

            return Ok(new { items, total });
        }

        // 4. تفاصيل الخصومات (التاب الثالث)
        [HttpGet("details/deductions")]
        public async Task<IActionResult> GetDeductions(int? month, int? year, string? search)
        {
            var query = _context.Deductions.Include(d => d.Employee).AsQueryable();

            if (month.HasValue && year.HasValue)
                query = query.Where(p => p.Date.Value.Month == month && p.Date.Value.Year == year);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Employee.FullName.Contains(search) || p.Notes.Contains(search));

            var items = await query.Select(d => new PayrollDetailDto(d.Employee.FullName, d.Amount, d.Date.Value, d.Notes)).ToListAsync();
            var total = items.Sum(x => x.Amount);

            return Ok(new { items, total });
        }

        // 5. تفاصيل السلف (التاب الرابع)
        [HttpGet("details/loans")]
        public async Task<IActionResult> GetLoans(int? month, int? year, string? search)
        {
            var query = _context.Loans.Include(l => l.Employee).AsQueryable();

            if (month.HasValue && year.HasValue)
                query = query.Where(p => p.Date.Value.Month == month && p.Date.Value.Year == year);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Employee.FullName.Contains(search) || p.Notes.Contains(search));

            var items = await query.Select(l => new PayrollDetailDto(l.Employee.FullName, l.Amount, l.Date.Value, l.Notes)).ToListAsync();
            var total = items.Sum(x => x.Amount);

            return Ok(new { items, total });
        }
    }
}