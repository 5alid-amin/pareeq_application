namespace bareeq.DTOs.Representative
{
    // لاستقبال بيانات الفاتورة من الفرونت إند
    public class InvoiceCreateDto
    {
        public int VehicleId { get; set; } // المعرف الذي سنستخدمه لجلب المندوب
        public int PaymentMethod { get; set; }
        public List<InvoiceItemDto> Items { get; set; }
    }

    public class InvoiceItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    // لإرسال بيانات المخزون المتاحة في العربة للمندوب
    public class VehicleInventoryDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
