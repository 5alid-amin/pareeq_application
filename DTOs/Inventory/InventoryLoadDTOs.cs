namespace bareeq.DTOs.Inventory
{
    public class LowStockProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        public int MinThreshold { get; set; }
        // النسبة المئوية لمؤشر النفاذ
        public double StockPercentage { get; set; }
    }

    //public class CategoryDto
    //{
    //    public int CategoryId { get; set; }
    //    public string CategoryName { get; set; }
    //}

    public class ProductSimpleDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        // ضفت دول عشان الكارت "تفاصيل الصنف الحالي"
        public string Unit { get; set; } 
    }
    public class SupplyTransactionDto
    {
        public int ProductId { get; set; }
        public int AddedQuantity { get; set; } // الكمية الجديدة اللي بنضيفها
        public string Notes { get; set; }
    }
}
