using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;

namespace bareeq.Controllers.Representative
{
    [ApiController]
    [Route("api/[controller]")]
    public class SalesHistoryController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SalesHistoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. جلب ملخص المبيعات وقائمة الفواتير لعربة معينة
        [HttpGet("vehicle/{vehicleId}")]
        public async Task<IActionResult> GetVehicleSales(int vehicleId, [FromQuery] string? searchTerm, [FromQuery] DateTime? date)
        {
            var query = _context.Invoices
                .Where(i => i.VehicleId == vehicleId)
                .Include(i => i.InvoiceItems)
                .AsQueryable();

            // الفلترة والبحث
            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(i => i.InvoiceId.ToString().Contains(searchTerm));

            if (date.HasValue)
                query = query.Where(i => i.InvoiceDate.Value.Date == date.Value.Date);

            var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();

            // بناء الرد
            var response = new SalesHistoryResponseDto
            {
                Summary = new SalesSummaryDto
                {
                    TotalSales = invoices.Sum(i => i.TotalAmount ?? 0),
                    TotalInvoices = invoices.Count,
                    TotalItemsCount = invoices.Sum(i => i.InvoiceItems.Sum(ii => ii.Quantity))
                },
                Invoices = invoices.Select(i => new InvoiceListDto
                {
                    InvoiceId = i.InvoiceId,
                    InvoiceDate = i.InvoiceDate,
                    TotalAmount = i.TotalAmount,
                    PaymentMethod = MapPaymentMethod(i.PaymentMethod)
                }).ToList()
            };

            return Ok(response);
        }

        // 2. ميثود التفاصيل (عند الضغط على العين)
        [HttpGet("{id}/vehicle/{vehicleId}")]
        public async Task<IActionResult> GetInvoiceDetails(int id, int vehicleId)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Vehicle)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == vehicleId);

            if (invoice == null) return NotFound("الفاتورة غير موجودة أو لا تتبع هذه المركبة");

            var representative = await _context.Employees
                .FirstOrDefaultAsync(e => e.CurrentVehicle == vehicleId && e.JobTitle == "مندوب");

            var details = new InvoiceDetailsDto
            {
                InvoiceId = invoice.InvoiceId,
                VehicleName = invoice.Vehicle?.VehicleName ?? "N/A",
                RepresentativeName = representative.FullName, // هنا ممكن تربط بموديل الموظفين لو متاح
                InvoiceDate = invoice.InvoiceDate,
                PaymentMethod = MapPaymentMethod(invoice.PaymentMethod),
                TotalAmount = invoice.TotalAmount,
                Items = invoice.InvoiceItems.Select(ii => new InvoiceItemsDto
                {
                    ProductId = ii.ProductId,
                    ProductName = ii.Product?.ProductName ?? "منتج غير معروف",
                    Quantity = ii.Quantity,
                    UnitPrice = ii.UnitPrice,
                    SubTotal = ii.SubTotal ?? (ii.Quantity * ii.UnitPrice)
                }).ToList()
            };

            return Ok(details);
        }

        // 3. تعديل فاتورة وتحديث مخزون السيارة
        [HttpPut("{id}/vehicle/{vehicleId}")]
        public async Task<IActionResult> UpdateInvoice(int id, int vehicleId, [FromBody] UpdateInvoiceDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.InvoiceItems)
                    .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == vehicleId);

                if (invoice == null) return NotFound();

                decimal newTotal = 0;

                foreach (var itemDto in dto.Items)
                {
                    var originalItem = invoice.InvoiceItems.FirstOrDefault(it => it.ProductId == itemDto.ProductId);
                    if (originalItem != null)
                    {
                        int quantityDiff = itemDto.Quantity - originalItem.Quantity;

                        var stock = await _context.VehicleStocks
                            .FirstOrDefaultAsync(vs => vs.VehicleId == vehicleId && vs.ProductId == itemDto.ProductId);

                        if (stock != null) stock.CurrentQuantity -= quantityDiff;

                        originalItem.Quantity = itemDto.Quantity;
                        originalItem.SubTotal = originalItem.Quantity * originalItem.UnitPrice;
                        newTotal += originalItem.SubTotal ?? 0;
                    }
                }

                invoice.PaymentMethod = dto.PaymentMethod;
                invoice.TotalAmount = newTotal;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم التعديل وتحديث المخزون", newTotal });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(ex.Message);
            }
        }

        // 4. حذف فاتورة ورد الكميات للمخزون
        [HttpDelete("{id}/vehicle/{vehicleId}")]
        public async Task<IActionResult> DeleteInvoice(int id, int vehicleId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.InvoiceItems)
                    .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == vehicleId);

                if (invoice == null) return NotFound();

                foreach (var item in invoice.InvoiceItems)
                {
                    var stock = await _context.VehicleStocks
                        .FirstOrDefaultAsync(vs => vs.VehicleId == vehicleId && vs.ProductId == item.ProductId);

                    if (stock != null) stock.CurrentQuantity += item.Quantity;
                }

                _context.Invoices.Remove(invoice);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم حذف الفاتورة واسترداد المخزون" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(ex.Message);
            }
        }

        // Helper Mapping لمطابقة طلبك
        private string MapPaymentMethod(int? methodId)
        {
            return methodId switch
            {
                1 => "كاش",
                2 => "فيزا",
                3 => "محفظة",
                _ => "غير محدد"
            };
        }
    }
}
