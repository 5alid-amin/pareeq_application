using System;
using System.Collections.Generic;

namespace bareeq.Data.Representative;

public partial class Invoice
{
    public int InvoiceId { get; set; }

    public int? RepId { get; set; }

    public int? VehicleId { get; set; }

    public DateTime? InvoiceDate { get; set; }

    public decimal? TotalAmount { get; set; }

    public int? PaymentMethod { get; set; }

    public virtual ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();

    public virtual Vehicle? Vehicle { get; set; }
}
