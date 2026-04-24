namespace bareeq.DTOs.Accountant
{
    public class DashboardSummaryDto
    {
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetProfit { get; set; }
    }

    public class ExpenseAnalyticsDto
    {
        public string CategoryName { get; set; }
        public decimal TotalAmount { get; set; }
        public double Percentage { get; set; }
    }

    public class TopVehicleDto
    {
        public string VehicleName { get; set; }
        public decimal Revenue { get; set; }
        public double GrowthPercentage { get; set; }
    }
}
