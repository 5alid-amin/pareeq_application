namespace bareeq.DTOs.Inventory
{

    public class VehicleProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int? CurrentQuantity { get; set; }
    }
    public class ReturnRequestDto
    {
        public int VehicleId { get; set; }
        public List<ReturnItemDto> Items { get; set; }
    }

    public class ReturnItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; } // "تالف", "منتهي الصلاحية", "فائض مخزون", إلخ
        public string Notes { get; set; }
    }
}
