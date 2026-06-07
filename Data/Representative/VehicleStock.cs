using bareeq.Data.Inventory;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Representative;

public partial class VehicleStock
{
    public int VehicleId { get; set; }

    public int ProductId { get; set; }

    public int? CurrentQuantity { get; set; }

    public string? ProductStatus { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Vehicle Vehicle { get; set; } = null!;
}
