namespace bareeq.DTOs.Manager
{
    // عرض مختصر للكروت بره
    public class VehicleSummaryDto
    {
        public int VehicleId { get; set; }
        public string VehicleName { get; set; }
        public string PlateNumber { get; set; }
        public string Status { get; set; }
        public string RepresentativeName { get; set; }
        public string DriverName { get; set; }
        public string Model { get; set; }
    }

    // الكلاس اللي هيشيل الداتا والإحصائيات مع بعض
    public class VehicleListResponseDto
    {
        public List<VehicleSummaryDto> Vehicles { get; set; }
        public int TotalCount { get; set; }
        public int ActiveCount { get; set; }
        public int InactiveCount { get; set; }
    }

    // التفاصيل الكاملة اللي بتظهر في المودال
    public class VehicleDetailsDto
    {
        public int VehicleId { get; set; }
        public string VehicleName { get; set; }
        public string PlateNumber { get; set; }
        public string Model { get; set; }
        public string Status { get; set; }
        public int? RepresentativeId { get; set; }
        public string RepresentativeName { get; set; }
        public string DriverName { get; set; }
    }

    // للإضافة والتعديل
    public class SaveVehicleDto
    {
        public string VehicleName { get; set; }
        public string PlateNumber { get; set; }
        public string Model { get; set; }
        public string Status { get; set; }
        public int? DriverId { get; set; }
        public int? RepresentativeId { get; set; }
    }
}
