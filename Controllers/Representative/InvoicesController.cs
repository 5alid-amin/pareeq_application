using bareeq.DTOs.Representative;
using bareeq.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace bareeq.Controllers.Representative
{
    [ApiController]
    [Route("api/representative/invoices")]
    [Authorize(Roles = "Representative")]
    public class InvoicesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InvoicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return null;
        }

        private string GetPaymentMethodName(int method)
        {
            return method switch
            {
                0 => "Cash",
                1 => "Visa",
                2 => "VodafoneCash",
                3 => "InstaPay",
                _ => "Unknown"
            };
        }

        private async Task<Vehicle?> GetAssignedVehicleAsync(int userId)
        {
            return await _context.Vehicles
                .FirstOrDefaultAsync(v => v.RepresentativeUserId == userId);
        }

        private IActionResult ErrorResponse(string message)
        {
            return BadRequest(new { message });
        }

        [HttpPost]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequestDto request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null) return Unauthorized(new { message = "Invalid representative identity." });

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null) return NotFound(new { message = "No assigned vehicle mapping found for representative." });

            if (request.Items == null || !request.Items.Any()) return ErrorResponse("Invoice must contain at least one item.");
            if (request.Items.Any(i => i.Quantity <= 0)) return ErrorResponse("All quantities must be positive.");
            
            if (request.PaymentMethod < 0 || request.PaymentMethod > 3) return ErrorResponse("Invalid payment method.");
            if ((request.PaymentMethod == 2 || request.PaymentMethod == 3) && string.IsNullOrWhiteSpace(request.ReceiptImageUrl))
            {
                return ErrorResponse("Receipt proof is required for digital wallet payments.");
            }

            var combinedItems = request.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new { ProductId = g.Key, Quantity = g.Sum(i => i.Quantity) })
                .ToList();

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var productIds = combinedItems.Select(i => i.ProductId).ToList();
                var stocks = await _context.VehicleStocks
                    .Include(vs => vs.Product)
                    .Where(vs => vs.VehicleId == assignedVehicle.VehicleId && productIds.Contains(vs.ProductId))
                    .ToListAsync();

                foreach (var item in combinedItems)
                {
                    var stock = stocks.FirstOrDefault(s => s.ProductId == item.ProductId);
                    if (stock == null) return ErrorResponse($"Product {item.ProductId} not found in assigned van stock.");
                    if ((stock.CurrentQuantity ?? 0) < item.Quantity) return ErrorResponse($"Insufficient stock for product {stock.Product.ProductName}.");
                }

                var invoice = new Invoice
                {
                    RepId = userId,
                    VehicleId = assignedVehicle.VehicleId,
                    InvoiceDate = DateTime.Now,
                    PaymentMethod = request.PaymentMethod,
                    ReceiptImageUrl = request.ReceiptImageUrl,
                    TotalAmount = 0
                };
                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync();

                decimal totalAmount = 0;
                int itemCount = 0;

                foreach (var item in combinedItems)
                {
                    var stock = stocks.First(s => s.ProductId == item.ProductId);
                    decimal unitPrice = stock.Product.SalePrice ?? 0m;
                    decimal subTotal = unitPrice * item.Quantity;

                    var invoiceItem = new InvoiceItem
                    {
                        InvoiceId = invoice.InvoiceId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = unitPrice
                    };
                    _context.InvoiceItems.Add(invoiceItem);

                    stock.CurrentQuantity -= item.Quantity;
                    _context.VehicleStocks.Update(stock);

                    totalAmount += subTotal;
                    itemCount += item.Quantity;
                }

                invoice.TotalAmount = totalAmount;
                _context.Invoices.Update(invoice);
                
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new InvoiceCreateResponseDto
                {
                    InvoiceId = invoice.InvoiceId,
                    InvoiceDate = invoice.InvoiceDate ?? DateTime.Now,
                    TotalAmount = totalAmount,
                    ItemCount = itemCount
                });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while creating the invoice." });
            }
        }
        [HttpGet]
        public async Task<IActionResult> GetInvoices([FromQuery] InvoiceListQuery query)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null) return Unauthorized(new { message = "Invalid representative identity." });

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null) return NotFound(new { message = "No assigned vehicle mapping found for representative." });

            var page = query.Page > 0 ? query.Page : 1;
            var pageSize = query.PageSize > 0 ? query.PageSize : 10;
            if (pageSize > 100) pageSize = 100;

            var dbQuery = _context.Invoices.AsNoTracking()
                .Include(i => i.InvoiceItems)
                .Where(i => i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value);

            if (query.From.HasValue)
            {
                var fromDate = query.From.Value.Date;
                dbQuery = dbQuery.Where(i => i.InvoiceDate >= fromDate);
            }

            if (query.To.HasValue)
            {
                var toDate = query.To.Value.Date.AddDays(1).AddTicks(-1);
                dbQuery = dbQuery.Where(i => i.InvoiceDate <= toDate);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim().ToLower();
                var matchingPaymentMethods = new[] { 0, 1, 2, 3 }
                    .Where(pm => GetPaymentMethodName(pm).ToLower().Contains(search))
                    .ToList();

                dbQuery = dbQuery.Where(i => 
                    i.InvoiceId.ToString() == search || 
                    matchingPaymentMethods.Contains(i.PaymentMethod)
                );
            }

            var totalCount = await dbQuery.CountAsync();
            var totalSalesAmount = await dbQuery.SumAsync(i => i.TotalAmount ?? 0m);
            var totalInvoiceCount = totalCount;
            // EF Core might not translate Sum over included collection in this way if empty, but we can do:
            var totalItemsSold = await dbQuery.SelectMany(i => i.InvoiceItems).SumAsync(ii => (int?)ii.Quantity) ?? 0;

            var invoicesDb = await dbQuery
                .OrderByDescending(i => i.InvoiceDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new
                {
                    i.InvoiceId,
                    i.InvoiceDate,
                    i.PaymentMethod,
                    i.TotalAmount,
                    ItemCount = i.InvoiceItems.Sum(ii => ii.Quantity)
                })
                .ToListAsync();

            var invoices = invoicesDb.Select(i => new InvoiceSummaryDto
            {
                InvoiceId = i.InvoiceId,
                InvoiceDate = i.InvoiceDate ?? DateTime.Now,
                PaymentMethod = GetPaymentMethodName(i.PaymentMethod),
                TotalAmount = i.TotalAmount ?? 0m,
                ItemCount = i.ItemCount
            }).ToList();

            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return Ok(new InvoiceListResponseDto
            {
                TotalCount = totalCount,
                TotalPages = totalPages,
                CurrentPage = page,
                TotalSalesAmount = totalSalesAmount,
                TotalInvoiceCount = totalInvoiceCount,
                TotalItemsSold = totalItemsSold,
                Invoices = invoices
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null) return Unauthorized(new { message = "Invalid representative identity." });

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null) return NotFound(new { message = "Invoice not found." }); // Not revealing vehicle assignment status per se, just "not found"

            var invoice = await _context.Invoices.AsNoTracking()
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value);

            if (invoice == null) return NotFound(new { message = "Invoice not found." });

            var detailDto = new InvoiceDetailDto
            {
                InvoiceId = invoice.InvoiceId,
                InvoiceDate = invoice.InvoiceDate ?? DateTime.Now,
                PaymentMethod = GetPaymentMethodName(invoice.PaymentMethod),
                ReceiptImageUrl = invoice.ReceiptImageUrl,
                TotalAmount = invoice.TotalAmount ?? 0m,
                Items = invoice.InvoiceItems.Select(ii => new InvoiceDetailItemDto
                {
                    InvoiceItemId = ii.InvoiceItemId,
                    ProductId = ii.ProductId,
                    ProductName = ii.Product.ProductName,
                    Quantity = ii.Quantity,
                    UnitPrice = ii.UnitPrice,
                    SubTotal = ii.SubTotal ?? (ii.Quantity * ii.UnitPrice)
                }).ToList()
            };

            return Ok(detailDto);
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvoice(int id, [FromBody] UpdateInvoiceRequestDto request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null) return Unauthorized(new { message = "Invalid representative identity." });

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null) return NotFound(new { message = "Invoice not found." });

            if (request.Items == null || !request.Items.Any()) return ErrorResponse("Invoice must contain at least one item.");
            if (request.Items.Any(i => i.Quantity <= 0)) return ErrorResponse("All quantities must be positive.");
            if (request.PaymentMethod < 0 || request.PaymentMethod > 3) return ErrorResponse("Invalid payment method.");

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.InvoiceItems)
                    .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value);

                if (invoice == null) return NotFound(new { message = "Invoice not found." });

                var currentReceipt = invoice.ReceiptImageUrl;
                var newReceipt = request.ReceiptImageUrl ?? currentReceipt;
                if ((request.PaymentMethod == 2 || request.PaymentMethod == 3) && string.IsNullOrWhiteSpace(newReceipt))
                {
                    return ErrorResponse("Receipt proof is required for digital wallet payments.");
                }

                var requestItemIds = request.Items.Select(i => i.InvoiceItemId).OrderBy(id => id).ToList();
                var existingItemIds = invoice.InvoiceItems.Select(i => i.InvoiceItemId).OrderBy(id => id).ToList();

                if (!requestItemIds.SequenceEqual(existingItemIds))
                {
                    return ErrorResponse("Cannot add or remove invoice items during edit. Item IDs must match exactly.");
                }

                var productIds = invoice.InvoiceItems.Select(i => i.ProductId).ToList();
                var stocks = await _context.VehicleStocks
                    .Include(vs => vs.Product)
                    .Where(vs => vs.VehicleId == assignedVehicle.VehicleId && productIds.Contains(vs.ProductId))
                    .ToListAsync();

                foreach (var reqItem in request.Items)
                {
                    var existingItem = invoice.InvoiceItems.First(i => i.InvoiceItemId == reqItem.InvoiceItemId);
                    var stock = stocks.FirstOrDefault(s => s.ProductId == existingItem.ProductId);
                    if (stock == null) return ErrorResponse($"Stock not found for product {existingItem.ProductId}.");

                    int availableForEdit = (stock.CurrentQuantity ?? 0) + existingItem.Quantity;
                    if (reqItem.Quantity > availableForEdit)
                    {
                        return ErrorResponse($"Insufficient stock for edit. Max available is {availableForEdit}.");
                    }
                }

                invoice.PaymentMethod = request.PaymentMethod;
                if (request.ReceiptImageUrl != null)
                {
                    invoice.ReceiptImageUrl = request.ReceiptImageUrl;
                }

                decimal newTotalAmount = 0;

                foreach (var reqItem in request.Items)
                {
                    var existingItem = invoice.InvoiceItems.First(i => i.InvoiceItemId == reqItem.InvoiceItemId);
                    var stock = stocks.First(s => s.ProductId == existingItem.ProductId);

                    int quantityDifference = reqItem.Quantity - existingItem.Quantity;
                    stock.CurrentQuantity -= quantityDifference;

                    existingItem.Quantity = reqItem.Quantity;
                    existingItem.SubTotal = existingItem.Quantity * existingItem.UnitPrice;

                    newTotalAmount += existingItem.SubTotal.Value;

                    _context.InvoiceItems.Update(existingItem);
                    _context.VehicleStocks.Update(stock);
                }

                invoice.TotalAmount = newTotalAmount;
                _context.Invoices.Update(invoice);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var detailDto = new InvoiceDetailDto
                {
                    InvoiceId = invoice.InvoiceId,
                    InvoiceDate = invoice.InvoiceDate ?? DateTime.Now,
                    PaymentMethod = GetPaymentMethodName(invoice.PaymentMethod),
                    ReceiptImageUrl = invoice.ReceiptImageUrl,
                    TotalAmount = invoice.TotalAmount ?? 0m,
                    Items = invoice.InvoiceItems.Select(ii => new InvoiceDetailItemDto
                    {
                        InvoiceItemId = ii.InvoiceItemId,
                        ProductId = ii.ProductId,
                        ProductName = stocks.First(s => s.ProductId == ii.ProductId).Product.ProductName,
                        Quantity = ii.Quantity,
                        UnitPrice = ii.UnitPrice,
                        SubTotal = ii.SubTotal ?? (ii.Quantity * ii.UnitPrice)
                    }).ToList()
                };

                return Ok(detailDto);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while updating the invoice." });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInvoice(int id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null) return Unauthorized(new { message = "Invalid representative identity." });

            var assignedVehicle = await GetAssignedVehicleAsync(userId.Value);
            if (assignedVehicle == null) return NotFound(new { message = "Invoice not found." });

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var invoice = await _context.Invoices
                    .Include(i => i.InvoiceItems)
                    .FirstOrDefaultAsync(i => i.InvoiceId == id && i.VehicleId == assignedVehicle.VehicleId && i.RepId == userId.Value);

                if (invoice == null) return NotFound(new { message = "Invoice not found." });

                var productIds = invoice.InvoiceItems.Select(i => i.ProductId).ToList();
                var stocks = await _context.VehicleStocks
                    .Where(vs => vs.VehicleId == assignedVehicle.VehicleId && productIds.Contains(vs.ProductId))
                    .ToListAsync();

                foreach (var item in invoice.InvoiceItems)
                {
                    var stock = stocks.FirstOrDefault(s => s.ProductId == item.ProductId);
                    if (stock == null)
                    {
                        await transaction.RollbackAsync();
                        return StatusCode(500, new { message = $"Critical error: VehicleStock row missing for product {item.ProductId} during delete." });
                    }
                    stock.CurrentQuantity += item.Quantity;
                    _context.VehicleStocks.Update(stock);
                }

                _context.InvoiceItems.RemoveRange(invoice.InvoiceItems);
                _context.Invoices.Remove(invoice);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return NoContent();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred while deleting the invoice." });
            }
        }
    }
}
