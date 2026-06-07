using bareeq.DTOs.Representative;
using bareeq.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using bareeq.Data.Representative;

namespace bareeq.Controllers.Representative
{
    [Route("api/[controller]")]
    [ApiController]
    public class SalesRecordController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SalesRecordController(ApplicationDbContext context)
        {
            _context = context;
        }

      
        [HttpGet("inventory/{vehicleId}")]
        public async Task<ActionResult<IEnumerable<VehicleInventoryDto>>> GetVehicleInventory(int vehicleId)
        {
            var inventory = await _context.VehicleStocks
                .Where(vs => vs.VehicleId == vehicleId && vs.CurrentQuantity > 0)
                .Select(vs => new VehicleInventoryDto
                {
                    ProductId = vs.ProductId,
                    ProductName = vs.Product.ProductName,
                    CurrentQuantity = vs.CurrentQuantity ?? 0,
                    UnitPrice = vs.Product.SalePrice ?? 0 
                })
                .ToListAsync();

            return Ok(inventory);
        }

      
        [HttpPost("create")]
        public async Task<IActionResult> CreateInvoice([FromBody] InvoiceCreateDto dto)
        {
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest("السلة فارغة.");

            var representative = await _context.Employees
                .FirstOrDefaultAsync(e => e.CurrentVehicle == dto.VehicleId);

            if (representative == null)
                return BadRequest("لا يوجد مندوب مسجل على هذه المركبة حالياً.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var invoice = new Invoice
                {
                    VehicleId = dto.VehicleId,
                    RepId = representative.EmployeeId,
                    InvoiceDate = DateTime.Now,
                    PaymentMethod = dto.PaymentMethod,
                    InvoiceItems = new List<InvoiceItem>(),
                    TotalAmount = 0
                };

                decimal total = 0;

                foreach (var itemDto in dto.Items)
                {
                    var stock = await _context.VehicleStocks
                        .Include(s => s.Product)
                        .FirstOrDefaultAsync(s => s.VehicleId == dto.VehicleId && s.ProductId == itemDto.ProductId);

                    if (stock == null || stock.CurrentQuantity < itemDto.Quantity)
                    {
                        return BadRequest($"الكمية المطلوبة من {stock?.Product?.ProductName ?? "المنتج"} غير متوفرة في العربة.");
                    }

                    decimal unitPrice = stock.Product.SalePrice ?? 0;
                    decimal subTotal = unitPrice * itemDto.Quantity;

                    invoice.InvoiceItems.Add(new InvoiceItem
                    {
                        ProductId = itemDto.ProductId,
                        Quantity = itemDto.Quantity,
                        UnitPrice = unitPrice,
                        SubTotal = subTotal
                    });

                    stock.CurrentQuantity -= itemDto.Quantity;

                    total += subTotal;
                }

                invoice.TotalAmount = total;
                _context.Invoices.Add(invoice);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { Message = "تم تسجيل الفاتورة بنجاح", InvoiceId = invoice.InvoiceId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"خطأ داخلي: {ex.Message}");
            }
        }
    }
}