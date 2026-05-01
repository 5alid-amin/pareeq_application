namespace bareeq.DTOs.Inventory
{
    // الـ DTO الخاص بعرض البيانات في الجدول
    public class RefillRequestDto
    {
        public int RequestId { get; set; }
        public string ProductName { get; set; }
        public string VehicleName { get; set; }
        public string PlateNumber { get; set; }
        public int RequestedQuantity { get; set; }
        public int VehicleCurrentQuantity { get; set; }
        public DateTime? RequestDate { get; set; }
        public int Status { get; set; } // 0: Pending, 1: Approved, 2: Delivered, 3: Rejected
        public string AdminNotes { get; set; }
    }

    // الـ DTO الخاص بتحديث الحالة
    public class UpdateRefillStatusDto
    {
        public int RequestId { get; set; }
        public int NewStatus { get; set; }
        public string? AdminNotes { get; set; }
    }
}
