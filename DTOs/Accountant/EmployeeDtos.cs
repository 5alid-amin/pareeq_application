namespace bareeq.DTOs.Accountant
{
    public class EmployeeAddDto
    {
        public string FullName { get; set; }
        public string JobTitle { get; set; }
        public string Phone { get; set; }
        public decimal BaseSalary { get; set; }
    }

    public class FinancialRecordDto
    {
        public int Id { get; set; }
        public decimal? Amount { get; set; }
        public DateTime? Date { get; set; }
        public string? Notes { get; set; }
    }

    public class EmployeeStatementDto
    {
        public decimal TotalBaseSalary { get; set; }
        public decimal TotalBonuses { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalLoans { get; set; }
        public List<FinancialRecordDto> Details { get; set; } = new List<FinancialRecordDto>();
    }

    // الـ DTO الخاص بعملية حفظ أو تعديل المرتب
    public class UpsertPayrollDto
    {
        public int EmployeeId { get; set; }
        public decimal BaseSalary { get; set; } 

    }

    public class FinancialEntryDto
    {
        public int EmployeeId { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string? Notes { get; set; } // تم التعديل لـ Notes بناءً على طلبك
    }

    // ممكن تستخدم كلاس واحد للتلاتة طالما الحقول متطابقة، أو تفصلهم كدة:
    public class LoanAddDto : FinancialEntryDto { }
    public class BonusAddDto : FinancialEntryDto { }
    public class DeductionAddDto : FinancialEntryDto { }

    public class FinancialUpdateDto
    {
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string? Notes { get; set; }
    }

    // كلاس خاص بتعديل المرتب (لأن حقوله مختلفة)
    public class PayrollUpdateDto
    {
        public decimal BaseSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
        public decimal NetSalary { get; set; }
        public DateTime PaymentDate { get; set; }
    }
}
