using bareeq.Data.Manager;
using bareeq.Data.Representative;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Accountant;

public partial class Employee
{
    public int EmployeeId { get; set; }

    public string FullName { get; set; } = null!;

    public string? JobTitle { get; set; }

    public string? Phone { get; set; }

    public decimal? BaseSalary { get; set; }

    public int? CurrentVehicle { get; set; }

    public bool IsManualPayroll { get; set; }

    public virtual ICollection<Bonuse> Bonuses { get; set; } = new List<Bonuse>();

    public virtual Vehicle? CurrentVehicleNavigation { get; set; }

    public virtual ICollection<Deduction> Deductions { get; set; } = new List<Deduction>();

    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();

    public virtual ICollection<Payroll> Payrolls { get; set; } = new List<Payroll>();

    public virtual ICollection<RevenueReceipt> RevenueReceipts { get; set; } = new List<RevenueReceipt>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
