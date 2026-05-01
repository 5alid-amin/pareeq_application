namespace bareeq.DTOs.Inventory
{
    public class VehicleSelectionDto
    {
        public int VehicleId { get; set; }
        public string PlateNumber { get; set; }
        public string DriverName { get; set; }
    }


    public class DeficitItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CurrentVehicleStock { get; set; }
        public int MinThreshold { get; set; }
        public int RequiredQuantity => MinThreshold - CurrentVehicleStock;
        public int MainStockAvailable { get; set; }
    }

    public class SingleItemLoadDto
    {
        public int VehicleId { get; set; }
        public int ProductId { get; set; }
        public int QuantityToLoad { get; set; }
    }
}
