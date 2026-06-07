using System;
using System.Collections.Generic;

namespace bareeq.Data.Accountant;

public partial class Payroll
{
    public int PayrollId { get; set; }

    public int EmployeeId { get; set; }

    public decimal FinalAmount { get; set; }

    public DateTime? PaymentDate { get; set; }

    public decimal? BaseSalary { get; set; }

    public virtual Employee Employee { get; set; } = null!;
}
