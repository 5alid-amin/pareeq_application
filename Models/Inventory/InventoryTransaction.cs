using System;
using System.Collections.Generic;

namespace bareeq.Models.Inventory;

public partial class InventoryTransaction
{
    public int TransactionId { get; set; }

    //public string TransactionCode { get; set; } = null!;

    public int ProductId { get; set; }

    public string TransactionType { get; set; } = null!;

    public int Quantity { get; set; }

    public int BalanceBefore { get; set; }

    public int BalanceAfter { get; set; }

    public int? VehicleId { get; set; }

    public DateTime? CreatedDate { get; set; }

    public string? Notes { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Vehicle? Vehicle { get; set; }
}
