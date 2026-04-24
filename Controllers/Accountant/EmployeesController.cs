using bareeq.DTOs.Accountant;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EmployeesController(ApplicationDbContext context)
    {
        _context = context;
    }
    //----------------------------------------------------------------------

    [HttpPost("add")]
    public async Task<IActionResult> AddEmployee([FromBody] EmployeeAddDto dto)
    {
        var employee = new Employee
        {
            FullName = dto.FullName,
            JobTitle = dto.JobTitle,
            Phone = dto.Phone,
            BaseSalary = dto.BaseSalary
        };

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إضافة الموظف بنجاح" });
    }
    //----------------------------------------------------------------------

    [HttpDelete("delete/{id}")]
    public async Task<IActionResult> DeleteEmployee(int id)
    {
        // بنجيب الموظف ومعاه كل السجلات المرتبطة بيه من الجداول التانية
        var employee = await _context.Employees
            .Include(e => e.Payrolls)    // جدول الرواتب (المسبب للمشكلة حالياً)
            .Include(e => e.Bonuses)     // جدول المكافآت
            .Include(e => e.Deductions)  // جدول الخصومات
            .Include(e => e.Loans)       // جدول السلف
            .FirstOrDefaultAsync(e => e.EmployeeId == id);

        if (employee == null) return NotFound(new { message = "الموظف غير موجود" });

        try
        {
            // 1. امسح سجلات الرواتب المرتبطة أولاً
            if (employee.Payrolls.Any()) _context.Payrolls.RemoveRange(employee.Payrolls);

            // 2. امسح باقي المتعلقات عشان ميرجعش يديك Error على جدول تاني
            if (employee.Bonuses.Any()) _context.Bonuses.RemoveRange(employee.Bonuses);
            if (employee.Deductions.Any()) _context.Deductions.RemoveRange(employee.Deductions);
            if (employee.Loans.Any()) _context.Loans.RemoveRange(employee.Loans);

            // 3. دلوقت تقدر تمسح الموظف بأمان
            _context.Employees.Remove(employee);

            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف الموظف وكل بياناته المالية بنجاح" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "حصلت مشكلة: " + (ex.InnerException?.Message ?? ex.Message) });
        }
    }

    //----------------------------------------------------------------------

    [HttpGet("all-employees")]
    public async Task<IActionResult> GetAllEmployees()
    {
       
        var employees = await _context.Employees
            .Select(e => new {
                e.EmployeeId,
                e.FullName,
                e.JobTitle
            })
            .ToListAsync();

        return Ok(employees);
    }

    //----------------------------------------------------------------------

    [HttpGet("{id}/statement")]
    public async Task<IActionResult> GetStatement(int id, int? month, int? year, string filterType = "salary")
    {
        var targetMonth = month ?? DateTime.Now.Month;
        var targetYear = year ?? DateTime.Now.Year;

        var emp = await _context.Employees.FindAsync(id);
        if (emp == null) return NotFound("الموظف غير موجود");

        var payroll = await _context.Payrolls
            .FirstOrDefaultAsync(p => p.EmployeeId == id && p.PaymentDate.HasValue && p.PaymentDate.Value.Month == targetMonth && p.PaymentDate.Value.Year == targetYear);
        var basesalary = payroll?.BaseSalary ?? 0m;

        var response = new EmployeeStatementDto
        {
            TotalBaseSalary = basesalary,
            TotalBonuses = await _context.Bonuses
                .Where(b => b.EmployeeId == id && b.Date.Value.Month == targetMonth && b.Date.Value.Year == targetYear)
                .SumAsync(b => b.Amount),
            TotalDeductions = await _context.Deductions
                .Where(d => d.EmployeeId == id && d.Date.Value.Month == targetMonth && d.Date.Value.Year == targetYear)
                .SumAsync(d => d.Amount),
            TotalLoans = await _context.Loans
                .Where(l => l.EmployeeId == id && l.Date.Value.Month == targetMonth && l.Date.Value.Year == targetYear)
                .SumAsync(l => l.Amount)
        };

        switch (filterType.ToLower())
        {
            case "bonuses":
                response.Details = await _context.Bonuses
                    .Where(b => b.EmployeeId == id && b.Date.Value.Month == targetMonth && b.Date.Value.Year == targetYear)
                    .Select(b => new FinancialRecordDto
                    {
                        Id = b.BonusId, // <--- أضف هذا السطر
                        Amount = b.Amount,
                        Date = b.Date,
                        Notes = b.Notes
                    }).ToListAsync();
                break;

            case "deductions":
                response.Details = await _context.Deductions
                    .Where(d => d.EmployeeId == id && d.Date.Value.Month == targetMonth && d.Date.Value.Year == targetYear)
                    .Select(d => new FinancialRecordDto
                    {
                        Id = d.DeductionId, // <--- أضف هذا السطر
                        Amount = d.Amount,
                        Date = d.Date,
                        Notes = d.Notes
                    }).ToListAsync();
                break;

            case "loans":
                response.Details = await _context.Loans
                    .Where(l => l.EmployeeId == id && l.Date.Value.Month == targetMonth && l.Date.Value.Year == targetYear)
                    .Select(l => new FinancialRecordDto
                    {
                        Id = l.LoanId, // <--- أضف هذا السطر
                        Amount = l.Amount,
                        Date = l.Date,
                        Notes = l.Notes
                    }).ToListAsync();
                break;

            default:
                // عرض كل سجلات المرتب النهائي من جدول الـ Payroll للموظف في الشهر والسنة المحددين
                response.Details = await _context.Payrolls
                    .Where(p => p.EmployeeId == id &&
                                p.PaymentDate.Value.Month == targetMonth &&
                                p.PaymentDate.Value.Year == targetYear)
                    .Select(p => new FinancialRecordDto
                    {
                        Id = p.PayrollId,           // التأكد من إرجاع الـ ID عشان التعديل والحذف يشتغلوا
                        Amount = p.BaseSalary,      // القيمة المالية
                        Date = p.PaymentDate,       // تاريخ العملية
                        Notes = "سجل مرتب يدوي"      // ملاحظة ثابتة أو ممكن تجيبها من حقل Notes لو موجود
                    })
                    .ToListAsync();                 // تنفيذ الاستعلام وتحويله لقائمة
                break;

        }
        return Ok(response);
    }

    //----------------------------------------------------------------------

    [HttpPost("add-manual-payroll")]
    public async Task<IActionResult> AddManualPayroll([FromBody] UpsertPayrollDto dto)
    {
        
        var emp = await _context.Employees.FindAsync(dto.EmployeeId);
        if (emp == null) return NotFound(new { message = "الموظف غير موجود" });

        
        if (!emp.IsManualPayroll)
        {
            emp.IsManualPayroll = true;
            
        }

        //// 3. اختبار الأمان (هل فات 30 يوم؟)
        //var lastPayroll = await _context.Payrolls
        //    .Where(p => p.EmployeeId == dto.EmployeeId)
        //    .OrderByDescending(p => p.PaymentDate)
        //    .FirstOrDefaultAsync();

        //if (lastPayroll != null && (DateTime.Now - lastPayroll.PaymentDate.Value).TotalDays < 30)
        //{
        //    return BadRequest(new { message = "لا يمكن إضافة مرتب جديد؛ الشهر لم ينتهِ بعد لهذا الموظف." });
        //}

        // 4. إنشاء سجل المرتب الجديد بالقيمة اللي جاية من الـ Window
        var newPayroll = new Payroll
        {
            EmployeeId = dto.EmployeeId,
            BaseSalary = dto.BaseSalary,
            // أضف السطر ده عشان تحل المشكلة
            FinalAmount = dto.BaseSalary,
            PaymentDate = DateTime.Now
        };

        _context.Payrolls.Add(newPayroll);

        // حفظ التغييرات (إضافة المرتب + تحديث حالة الموظف ليدوي)
        await _context.SaveChangesAsync();

        return Ok(new { message = "تم تسجيل المرتب اليدوي بنجاح وقدره " + dto.BaseSalary });
    }

    #region DeleteMethods
        // 1. حذف مكافأة
        [HttpDelete("bonus/{id}")]
        public async Task<IActionResult> DeleteBonus(int id)
        {
            var bonus = await _context.Bonuses.FindAsync(id);
            if (bonus == null) return NotFound();
            _context.Bonuses.Remove(bonus);
            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف المكافأة بنجاح" });
        }

        // 2. حذف خصم
        [HttpDelete("deduction/{id}")]
        public async Task<IActionResult> DeleteDeduction(int id)
        {
            var deduction = await _context.Deductions.FindAsync(id);
            if (deduction == null) return NotFound();
            _context.Deductions.Remove(deduction);
            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف الخصم بنجاح" });
        }

        // 3. حذف سلفة
        [HttpDelete("loan/{id}")]
        public async Task<IActionResult> DeleteLoan(int id)
        {
            var loan = await _context.Loans.FindAsync(id);
            if (loan == null) return NotFound();
            _context.Loans.Remove(loan);
            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف السلفة بنجاح" });
        }

        // 4. حذف سجل مرتب (Payroll)
        [HttpDelete("payroll/{id}")]
        public async Task<IActionResult> DeletePayroll(int id)
        {
            var payroll = await _context.Payrolls.FindAsync(id);
            if (payroll == null) return NotFound();
            _context.Payrolls.Remove(payroll);
            await _context.SaveChangesAsync();
            return Ok(new { message = "تم حذف سجل المرتب بنجاح" });
        }
    #endregion

    #region UpdateMethods
    // 5. تعديل مكافأة
    [HttpPut("bonus/{id}")]
    public async Task<IActionResult> UpdateBonus(int id, [FromBody] FinancialUpdateDto dto)
    {
        var bonus = await _context.Bonuses.FindAsync(id);
        if (bonus == null) return NotFound();

        bonus.Amount = dto.Amount;
        bonus.Notes = dto.Notes; // تم استخدام Notes
        bonus.Date = dto.Date;

        await _context.SaveChangesAsync();
        return Ok(new { message = "تم تحديث المكافأة بنجاح" });
    }

    // 6. تعديل خصم
    [HttpPut("deduction/{id}")]
    public async Task<IActionResult> UpdateDeduction(int id, [FromBody] FinancialUpdateDto dto)
    {
        var deduction = await _context.Deductions.FindAsync(id);
        if (deduction == null) return NotFound();

        deduction.Amount = dto.Amount;
        deduction.Notes = dto.Notes;
        deduction.Date = dto.Date;

        await _context.SaveChangesAsync();
        return Ok(new { message = "تم تحديث الخصم بنجاح" });
    }

    // 7. تعديل سلفة
    [HttpPut("loan/{id}")]
    public async Task<IActionResult> UpdateLoan(int id, [FromBody] FinancialUpdateDto dto)
    {
        var loan = await _context.Loans.FindAsync(id);
        if (loan == null) return NotFound();

        loan.Amount = dto.Amount;
        loan.Notes = dto.Notes;
        loan.Date = dto.Date;

        await _context.SaveChangesAsync();
        return Ok(new { message = "تم تحديث السلفة بنجاح" });
    }

    // 8. تعديل سجل مرتب (Payroll)
    [HttpPut("payroll/{id}")]
    public async Task<IActionResult> UpdatePayroll(int id, [FromBody] PayrollUpdateDto dto)
    {
        var payroll = await _context.Payrolls.FindAsync(id);
        if (payroll == null) return NotFound();

        payroll.BaseSalary = dto.BaseSalary;
        payroll.PaymentDate = dto.PaymentDate;

        await _context.SaveChangesAsync();
        return Ok(new { message = "تم تحديث سجل المرتب بنجاح" });
    }
    #endregion

    #region Add
    // 1. إضافة سلفة
    [HttpPost("add-loan")]
    public async Task<IActionResult> AddLoan([FromBody] LoanAddDto dto)
    {
        var loan = new Loan
        {
            EmployeeId = dto.EmployeeId,
            Amount = dto.Amount,
            Date = dto.Date,
            Notes = dto.Notes
        };

        _context.Loans.Add(loan);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إضافة السلفة بنجاح" });
    }

    // 2. إضافة مكافأة
    [HttpPost("add-bonus")]
    public async Task<IActionResult> AddBonus([FromBody] BonusAddDto dto)
    {
        // ملاحظة: اسم الكلاس في الموديل عندك Bonuse
        var bonus = new Bonuse
        {
            EmployeeId = dto.EmployeeId,
            Amount = dto.Amount,
            Date = dto.Date,
            Notes = dto.Notes
        };

        _context.Bonuses.Add(bonus);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إضافة المكافأة بنجاح" });
    }

    // 3. إضافة خصم
    [HttpPost("add-deduction")]
    public async Task<IActionResult> AddDeduction([FromBody] DeductionAddDto dto)
    {
        var deduction = new Deduction
        {
            EmployeeId = dto.EmployeeId,
            Amount = dto.Amount,
            Date = dto.Date,
            Notes = dto.Notes
        };

        _context.Deductions.Add(deduction);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم إضافة الخصم بنجاح" });
    }
    #endregion


    [HttpGet("monthly-report")]
    public async Task<ActionResult<IEnumerable<MonthlyEmployeeReportDto>>> GetMonthlyReport(int? month, int? year)
    {
        var payrollQuery = _context.Payrolls.AsQueryable();

        // 1. فلترة التاريخ للمدى المطلوب
        if (month.HasValue && year.HasValue)
        {
            var startDate = new DateTime(year.Value, month.Value, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);
            payrollQuery = payrollQuery.Where(p => p.PaymentDate >= startDate && p.PaymentDate <= endDate);
        }

        var report = await payrollQuery
        .Select(p => new {
            p.EmployeeId,
            EmployeeName = p.Employee != null ? p.Employee.FullName : "Unknown",
            BaseSalary = p.BaseSalary ?? 0,

            // هنا السر: بنجمع كل المكافآت اللي نزلت للموظف ده من يوم ما بدأ
            TotalBonuses = _context.Bonuses
                .Where(b => b.EmployeeId == p.EmployeeId)
                .Sum(b => (decimal?)b.Amount) ?? 0,

            // مجموع كل الخصومات التاريخية للموظف
            TotalDeductions = _context.Deductions
                .Where(d => d.EmployeeId == p.EmployeeId)
                .Sum(d => (decimal?)d.Amount) ?? 0,

            // مجموع كل السلف اللي لسه مسددهاش (أو كلها حسب منطقك)
            TotalLoans = _context.Loans
                .Where(l => l.EmployeeId == p.EmployeeId)
                .Sum(l => (decimal?)l.Amount) ?? 0,

            p.PaymentDate
        })
        .ToListAsync();

        // 3. تحويل الداتا للـ DTO النهائي وحساب الصافي
        var finalResult = report.Select(r => new MonthlyEmployeeReportDto(
            r.EmployeeId,
            r.EmployeeName,
            r.BaseSalary,
            r.TotalBonuses,
            r.TotalDeductions,
            r.TotalLoans,
            (r.BaseSalary + r.TotalBonuses - r.TotalDeductions - r.TotalLoans), // NetSalary
            r.PaymentDate.HasValue ? r.PaymentDate.Value.ToString("yyyy-MM-dd") : "N/A" // تحويل التاريخ لـ string
        )).ToList();

        return Ok(finalResult);
    }





















}