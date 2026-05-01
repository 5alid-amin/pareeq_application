namespace bareeq.DTOs.Manager
{
    // التقرير العام للمبيعات والماليات
    public class SalesReportDto
    {
        public decimal TotalSales { get; set; }
        public List<ChartItemDto> ChartData { get; set; }
        public List<VanPerformanceDto> VanSales { get; set; }
    }

    public class ChartItemDto
    {
        public string Label { get; set; }
        public decimal Revenue { get; set; } // الفواتير
        public decimal Profit { get; set; }  // صافي الربح
        public decimal Loss { get; set; }    // مصاريف + رواتب + مكافآت
    }

    public class VanPerformanceDto
    {
        public string VanId { get; set; }
        public string RepresentativeName { get; set; }
        public decimal TotalSalesToday { get; set; }
        public double Percentage { get; set; }
    }

    // تقرير المخزون
    public class InventoryReportDto
    {
        public List<CategoryPieDto> CategoryData { get; set; }
        public List<ProductRowDto> Products { get; set; }
    }

    public class CategoryPieDto
    {
        public string Name { get; set; }
        public double Value { get; set; } // النسبة المئوية
    }

    public class ProductRowDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Quantity { get; set; }
        public decimal SellingPrice { get; set; }
        public string Barcode { get; set; }
        public int MinQuantity { get; set; }
    }
}
