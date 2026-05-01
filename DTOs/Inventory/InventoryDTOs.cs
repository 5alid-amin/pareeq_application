namespace bareeq.DTOs.Inventory
{
    // 1. لعرض البيانات في الجدول الرئيسي---------------------------------------------------------------------------------------------
    public class ProductResponseDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Barcode { get; set; }
        public decimal? PurchasePrice { get; set; }
        public decimal? SalePrice { get; set; }
        public int CurrentQuantity { get; set; }
        public int MinThreshold { get; set; }
        public string Status { get; set; } // جيد - منخفض
    }

    // 2. للإحصائيات اللي فوق الجدول
    public class InventorySummaryDto
    {
        public int TotalProducts { get; set; }
        public int GoodStockCount { get; set; }
        public int LowStockCount { get; set; }
    }

    // 3. لإضافة منتج جديد
    public class CreateProductDto
    {
        public string ProductName { get; set; }
        public int CategoryId { get; set; }
        public string Barcode { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public int InitialQuantity { get; set; } // الكمية الابتدائية
        public int MinThresholdMainStock { get; set; }
        public int MinThresholdVehicle { get; set; }

    }

    // 4. للفئات
    public class CategoryDto
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
    }



    //---------------------------------------------------------------------------------------------


}
