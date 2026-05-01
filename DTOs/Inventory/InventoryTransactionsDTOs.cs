namespace bareeq.DTOs.Inventory
{
    public class InventoryMovementDto
    {
        public int ProductId { get; set; }
        public string Type { get; set; } // تزويد، هالك، إلخ
        public int Quantity { get; set; }
        public int? VehicleId { get; set; } // للسيارات
        public string? Notes { get; set; }
    }

    public class MovementHistoryDto
    {
        public string MovementId { get; set; } // MOV-001
        public DateTime Date { get; set; }
        public string Type { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public int BalanceAfter { get; set; }
        public string? Reference { get; set; } // اسم المندوب أو رقم الإذن
    }
}
