namespace bareeq.DTOs.Accountant
{
    public class RevenueCreateUpdateDto
    {
        public int EmployeeId { get; set; }
        public int? VehicleId { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string Statement { get; set; }
    }
    public class RevenueReadDto
    {
        public int ReceiptId { get; set; }
        public string EmployeeName { get; set; }
        public string VehiclePlate { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string Statement { get; set; }
    }
}
