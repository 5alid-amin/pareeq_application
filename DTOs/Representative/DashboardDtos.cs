using System.Collections.Generic;

namespace bareeq.DTOs.Representative
{
    /// <summary>
    /// Represents the data returned to the representative dashboard frontend.
    /// This DTO aggregates daily metrics and is intended for read-only display.
    /// </summary>
    public class RepresentativeDashboardDto
    {
        public string RepresentativeName { get; set; } = string.Empty;
        public string VehicleCode { get; set; } = string.Empty;
        public string LicensePlate { get; set; } = string.Empty;
        public decimal TodaySales { get; set; }
        public int TotalUnitsInVan { get; set; }
        public int TodayOperationsCount { get; set; }
        public List<DailySalesDto> Last7DaysSales { get; set; } = new List<DailySalesDto>();
    }

    public class DailySalesDto
    {
        public string Date { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}
