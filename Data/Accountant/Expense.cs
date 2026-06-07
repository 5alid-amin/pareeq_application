using bareeq.Data.Representative;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Accountant;

public partial class Expense
{
    public int ExpenseId { get; set; }

    public int CategoryId { get; set; }

    public int? VehicleId { get; set; }

    public decimal Amount { get; set; }

    public DateTime? Date { get; set; }

    public string? Statement { get; set; }

    public virtual ExpenseCategory Category { get; set; } = null!;

    public virtual Vehicle? Vehicle { get; set; }
}
