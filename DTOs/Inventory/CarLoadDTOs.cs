namespace bareeq.DTOs.Inventory
{
    // لبيانات السيارات في الداشبورد الرئيسية
    public class VehicleSummaryDTO
    {
        public int VehicleId { get; set; }
        public string VehicleName { get; set; }
        public string PlateNumber { get; set; }
        public string Status { get; set; }
        public int TotalItemsCount { get; set; }    
        public int LowStockItemsCount { get; set; }
        public decimal TotalStockValue { get; set; }
        public string DriverName { get; set; }
    }


    public class VehicleStockPageDTO
    {
        // بيانات الملخص (Boxes اللي فوق)
        public int TotalItems { get; set; }           // إجمالي الأصناف (4)
        public int GoodStockCount { get; set; }      // أصناف جيدة (3)
        public int LowStockCount { get; set; }       // أصناف منخفضة (1)
        public decimal TotalStockValue { get; set; } // إجمالي القيمة (1,714 ج.م)

        // بيانات الجدول
        public List<VehicleStockItemDTO> Items { get; set; }
    }

    public class VehicleStockItemDTO
    {
        public int ProductId { get; set; }
        public string ProductBarcode { get; set; } // PRD-001
        public string ProductName { get; set; }
        public int CurrentQuantity { get; set; }
        public int MinThreshold { get; set; }      // الحد الأدنى
        public decimal SalePrice { get; set; }     // سعر البيع
        public decimal TotalLineValue { get; set; } // القيمة (الكمية * السعر)
        public string Status { get; set; }         // الحالة (جيد / منخفض)
    }




    // للمنتجات اللي هتظهر في لستة "إضافة صنف" (بكمية المخزن الرئيسي)
    public class ProductForLoadDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal SalePrice { get; set; }
        public int AvailableInMainStock { get; set; } // الكمية المتاحة حالياً
    }

    // الطلب اللي جاي من الفرونت عند الضغط على "تأكيد وإصدار طلب التحميل"
    public class LoadRequestDTO
    {
        public int VehicleId { get; set; }
        public List<LoadItemDTO> Items { get; set; }
    }

    public class LoadItemDTO
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }


}
