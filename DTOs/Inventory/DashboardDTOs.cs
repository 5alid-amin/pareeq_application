namespace bareeq.DTOs.Inventory
{
    public class DashboardDto
    {
        public SummaryCardsDto SummaryCards { get; set; }
        public List<LowStockAlertDto> LowStockAlerts { get; set; }
        public List<MostRequestedProductDto> MostRequestedProducts { get; set; }
    }

    public class SummaryCardsDto
    {
        public int TotalProducts { get; set; }
        public int TotalUnits { get; set; }
        public decimal TotalCapitalValue { get; set; }
        public int LowStockItemsCount { get; set; }
        public int PendingRefillRequests { get; set; }
    }

    public class LowStockAlertDto
    {
        public string ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        public int MinThreshold { get; set; }
        public double Percentage { get; set; } // عشان الـ Progress Bar
    }

    public class MostRequestedProductDto
    {
        public string ProductName { get; set; }
        public int RequestCount { get; set; }
        public string StatusTag { get; set; } // منتج عالي الحركة مثلاً
    }
}
