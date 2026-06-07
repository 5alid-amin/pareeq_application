namespace bareeq.DTOs.Representative
{
        // الكائن الرئيسي اللي شايل بيانات الصفحة بالكامل
        public class RepresentativeDashboardDto
        {
            public string RepresentativeName { get; set; } = string.Empty;
            public string VehicleName { get; set; } = string.Empty;
            public string PlateNumber { get; set; } = string.Empty;

            // الكروت (KPIs)
            public decimal TodaySales { get; set; }
            public int TodayInvoicesCount { get; set; }
            public int TotalItemsInVehicle { get; set; }
            public double SalesGrowthPercentage { get; set; } // نسبة النمو مقارنة بالأمس

            // بيانات الرسم البياني
            public List<ChartDataPoint> SalesChart { get; set; } = new();
        }

        public class ChartDataPoint
        {
            public string Day { get; set; } = string.Empty; // اسم اليوم (السبت، الأحد...)
            public decimal Amount { get; set; }
        }
}
