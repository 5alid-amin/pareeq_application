namespace bareeq.DTOs.Manager
{
    // الـ DTO الأساسي للملخص
    public class DashboardSummaryDto
    {
        public int TotalVans { get; set; }
        public int ActiveVans { get; set; }
        public decimal TotalSales { get; set; }
        public decimal NetProfit { get; set; }
        public List<StatusCountDto> StatusDistribution { get; set; }
    }

    // الكلاس اللي كان ناقص ومطلع لك ايرور
    public class StatusCountDto
    {
        public string Label { get; set; }
        public int Count { get; set; }
    }

    // داتا الرسم البياني
    public class ChartDataDto
    {
        public string Label { get; set; }
        public decimal Sales { get; set; }
        public decimal Profit { get; set; }
    }

    // داتا جدول العربيات
    public class TopVanDto
    {
        public int VehicleId { get; set; }
        public string VehicleName { get; set; }
        public string DriverName { get; set; }
        public decimal TotalSales { get; set; }
        public int TripsCount { get; set; }
        public double Efficiency { get; set; }
    }
}