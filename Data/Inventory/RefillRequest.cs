using bareeq.Data.Representative;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Inventory;

public partial class RefillRequest
{
    public int RequestId { get; set; }

    public int ProductId { get; set; }

    public int VehicleId { get; set; }

    public int RepId { get; set; }

    public int RequestedQuantity { get; set; }

    public int CurrentQuantityInVehicle { get; set; }

    public DateTime? RequestDate { get; set; }

    public int? Status { get; set; }

    public string? AdminNotes { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Vehicle Vehicle { get; set; } = null!;
}
