using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace bareeq.DTOs.Representative
{
    public class CreateRestockItemDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "ProductId must be positive")]
        public int ProductId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "RequestedQuantity must be positive")]
        public int RequestedQuantity { get; set; }

        [MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
        public string? Notes { get; set; }
    }

    public class CreateRestockRequestDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one item is required")]
        public List<CreateRestockItemDto> Items { get; set; } = new();
    }

    public class RestockCreateResponseDto
    {
        public int CreatedCount { get; set; }
        public List<RestockRequestDto> Requests { get; set; } = new();
    }

    public class RestockRequestDto
    {
        public int RequestId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public int RequestedQuantity { get; set; }
        public int CurrentQuantityInVehicle { get; set; }
        public DateTime? RequestDate { get; set; }
        public string Status { get; set; } = null!;
        public string StatusLabel { get; set; } = null!;
        public string? Notes { get; set; }
    }

    public class UpdateRestockRequestDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "ProductId must be positive")]
        public int ProductId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "RequestedQuantity must be positive")]
        public int RequestedQuantity { get; set; }

        [MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
        public string? Notes { get; set; }
    }

    public class ErrorResponseDto
    {
        public string Message { get; set; } = null!;
    }
}
