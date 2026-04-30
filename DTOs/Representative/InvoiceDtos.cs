using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace bareeq.DTOs.Representative
{
    public class CreateInvoiceRequestDto
    {
        [Required]
        [Range(0, 3, ErrorMessage = "Payment method must be between 0 and 3.")]
        public int PaymentMethod { get; set; }

        [MaxLength(1000, ErrorMessage = "ReceiptImageUrl cannot exceed 1000 characters.")]
        public string? ReceiptImageUrl { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one item is required.")]
        public List<InvoiceItemRequestDto> Items { get; set; } = new List<InvoiceItemRequestDto>();
    }

    public class InvoiceItemRequestDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Product ID must be greater than 0.")]
        public int ProductId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
        public int Quantity { get; set; }
    }

    public class InvoiceCreateResponseDto
    {
        public int InvoiceId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
    }

    public class InvoiceListQuery
    {
        public string? Search { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
        public int PageSize { get; set; } = 10;
    }

    public class InvoiceListResponseDto
    {
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public decimal TotalSalesAmount { get; set; }
        public int TotalInvoiceCount { get; set; }
        public int TotalItemsSold { get; set; }
        public List<InvoiceSummaryDto> Invoices { get; set; } = new List<InvoiceSummaryDto>();
    }

    public class InvoiceSummaryDto
    {
        public int InvoiceId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string PaymentMethod { get; set; } = null!;
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
    }

    public class InvoiceDetailDto
    {
        public int InvoiceId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string PaymentMethod { get; set; } = null!;
        public string? ReceiptImageUrl { get; set; }
        public decimal TotalAmount { get; set; }
        public List<InvoiceDetailItemDto> Items { get; set; } = new List<InvoiceDetailItemDto>();
    }

    public class InvoiceDetailItemDto
    {
        public int InvoiceItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class UpdateInvoiceRequestDto
    {
        [Required]
        [Range(0, 3, ErrorMessage = "Payment method must be between 0 and 3.")]
        public int PaymentMethod { get; set; }

        [MaxLength(1000, ErrorMessage = "ReceiptImageUrl cannot exceed 1000 characters.")]
        public string? ReceiptImageUrl { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one item is required.")]
        public List<UpdateInvoiceItemRequestDto> Items { get; set; } = new List<UpdateInvoiceItemRequestDto>();
    }

    public class UpdateInvoiceItemRequestDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Invoice Item ID must be greater than 0.")]
        public int InvoiceItemId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0.")]
        public int Quantity { get; set; }
    }
}
