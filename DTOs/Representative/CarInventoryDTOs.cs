// DTOs/Inventory/VehicleStockResponseDTO.cs
public class VehicleStockResponseDTO
{
    public int ProductId { get; set; }
    public string ProductName { get; set; }
    public int CurrentQuantity { get; set; }
    public int MinThresholdVehicle { get; set; }
    public decimal SalePrice { get; set; }
}

// DTOs/Car/CreateRefillRequestDTO.cs
public class CreateRefillRequestDTO
{
    public int ProductId { get; set; }
    public int RequestedQuantity { get; set; }
    public int VehicleId { get; set; }
}
// 1. DTO للمنتجات المتاحة للاختيار
public class ProductLookupDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; }
}

// 2. DTO لعرض الطلبات المعلقة في الجدول
public class PendingRequestDto
{
    public int RequestId { get; set; }
    public string ProductName { get; set; }
    public int RequestedQuantity { get; set; }
    public DateTime? RequestDate { get; set; }
    public int Status { get; set; } // هيكون دايماً 0 هنا
    public string AdminNotes { get; set; }
}
public class UpdateRefillRequestDto
{
    public int ProductId { get; set; }
    public int RequestedQuantity { get; set; }
}