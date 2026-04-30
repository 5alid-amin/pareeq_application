using bareeq.Models.Accountant;
using bareeq.Models.Car;
using bareeq.Models.Inventory;
using bareeq.Models.Managerial;
using System;
using System.Collections.Generic;

namespace bareeq.Models;

public partial class Vehicle
{
    public int VehicleId { get; set; }

    public string PlateNumber { get; set; } = null!;

    public string VehicleName { get; set; } = null!;

    public string? Model { get; set; }

    public string? Status { get; set; }

    public int? RepresentativeUserId { get; set; }

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public virtual ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<RefillRequest> RefillRequests { get; set; } = new List<RefillRequest>();

    public virtual ICollection<RevenueReceipt> RevenueReceipts { get; set; } = new List<RevenueReceipt>();

    public virtual User? RepresentativeUser { get; set; }

    public virtual ICollection<VehicleStock> VehicleStocks { get; set; } = new List<VehicleStock>();
}
