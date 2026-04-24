using System;
using System.Collections.Generic;

namespace bareeq.Models.Inventory;

public partial class MainStock
{
    public int ProductId { get; set; }

    public int? CurrentQuantity { get; set; }

    public DateTime? LastUpdated { get; set; }

    public virtual Product Product { get; set; } = null!;
}
