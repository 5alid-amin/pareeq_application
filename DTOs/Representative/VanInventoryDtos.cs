namespace bareeq.DTOs.Representative
{
    public class VanInventoryItemDto
    {
        public int ProductId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int CurrentQuantity { get; set; }
        public int MinQuantity { get; set; }
        public decimal SalePrice { get; set; }
        public bool IsLowStock { get; set; }
    }
}
