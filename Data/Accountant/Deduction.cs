using System;
using System.Collections.Generic;

namespace bareeq.Data.Accountant;

public partial class Deduction
{
    public int DeductionId { get; set; }

    public int EmployeeId { get; set; }

    public decimal Amount { get; set; }

    public DateTime? Date { get; set; }

    public string? Notes { get; set; }

    public virtual Employee Employee { get; set; } = null!;
}
