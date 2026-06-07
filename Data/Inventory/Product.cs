using bareeq.Data.Representative;
using System;
using System.Collections.Generic;

namespace bareeq.Data.Inventory;

public partial class Product
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = null!;

    public int CategoryId { get; set; }

    public decimal? PurchasePrice { get; set; }

    public decimal? SalePrice { get; set; }

    public string? Barcode { get; set; }

    public int? MinThresholdMainStock { get; set; }

    public int? MinThresholdVehicle { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();

    public virtual MainStock? MainStock { get; set; }

    public virtual ICollection<RefillRequest> RefillRequests { get; set; } = new List<RefillRequest>();

    public virtual ICollection<VehicleStock> VehicleStocks { get; set; } = new List<VehicleStock>();
}
