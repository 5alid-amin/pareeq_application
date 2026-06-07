using bareeq.Data.Representative;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Accountant;

public partial class RevenueReceipt
{
    public int ReceiptId { get; set; }

    public int EmployeeId { get; set; }

    public int? VehicleId { get; set; }

    public decimal Amount { get; set; }

    public DateTime? Date { get; set; }

    public string? Statement { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual Vehicle? Vehicle { get; set; }
}
