namespace bareeq.DTOs.Representative
{// الكائن الشامل الذي يرجع للصفحة (الملخص + القائمة)
    public class SalesHistoryResponseDto
    {
        public SalesSummaryDto Summary { get; set; }
        public List<InvoiceListDto> Invoices { get; set; }
    }

    public class SalesSummaryDto
    {
        public decimal TotalSales { get; set; }
        public int TotalInvoices { get; set; }
        public int TotalItemsCount { get; set; }
    }

    public class InvoiceListDto
    {
        public int InvoiceId { get; set; }
        public DateTime? InvoiceDate { get; set; }
        public string PaymentMethod { get; set; }
        public decimal? TotalAmount { get; set; }
    }

    public class InvoiceDetailsDto
    {
        public int InvoiceId { get; set; }
        public string VehicleName { get; set; }
        public string RepresentativeName { get; set; }
        public DateTime? InvoiceDate { get; set; }
        public string PaymentMethod { get; set; }
        public decimal? TotalAmount { get; set; }
        public List<InvoiceItemsDto> Items { get; set; }
    }

    public class InvoiceItemsDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class UpdateInvoiceDto
    {
        public int PaymentMethod { get; set; } // 1, 2, or 3
        public List<UpdateItemDto> Items { get; set; }
    }

    public class UpdateItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
