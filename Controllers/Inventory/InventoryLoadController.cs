using bareeq.DTOs.Inventory;
using bareeq.Data;
using bareeq.Data.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryLoadController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public InventoryLoadController( ApplicationDbContext context)
        {
            _context = context;
        }

       //-----------------------------------------------------------------------------------------------------------------
        [HttpPost("ProcessSupply")]
        public async Task<IActionResult> ProcessInventorySupply([FromBody] List<SupplyTransactionDto> supplyItems)
        {
            if (supplyItems == null || !supplyItems.Any())
                return BadRequest("قائمة التزويد فارغة");

           
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var item in supplyItems)
                {
                 
                    var stock = await _context.MainStocks
                        .FirstOrDefaultAsync(s => s.ProductId == item.ProductId);

                    if (stock == null) continue;

                    int oldQuantity = stock.CurrentQuantity ?? 0 ;
                    int newQuantity = oldQuantity + item.AddedQuantity;

                   
                    stock.CurrentQuantity = newQuantity;
                    stock.LastUpdated = DateTime.Now;

                    var invTransaction = new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        TransactionType = "تزويد", 
                        Quantity = item.AddedQuantity,
                        BalanceBefore = oldQuantity,
                        BalanceAfter = newQuantity,
                        CreatedDate = DateTime.Now,
                        Notes = item.Notes
                    };

                    _context.InventoryTransactions.Add(invTransaction);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم تحديث المخزن بنجاح وتسجيل الحركات" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"حدث خطأ أثناء المعالجة: {ex.Message}");
            }
        }

        //-----------------------------------------------------------------------------------------------------------------

        [HttpGet("LowStock")]
        public async Task<ActionResult<IEnumerable<LowStockProductDto>>> GetLowStockProducts(
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null)
        {
            var query = _context.Products
                .Include(p => p.MainStock)
                .AsQueryable();

            query = query.Where(p => (p.MainStock.CurrentQuantity ?? 0) < (p.MinThresholdMainStock ?? 0));

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search));

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            var result = await query.Select(p => new LowStockProductDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                CurrentQuantity = p.MainStock.CurrentQuantity ?? 0,
                MinThreshold = p.MinThresholdMainStock ?? 0,
                StockPercentage = p.MinThresholdMainStock > 0
                 ? (double)Math.Round((decimal)(p.MainStock.CurrentQuantity ?? 0) / (decimal)(p.MinThresholdMainStock ?? 1) * 100, 2)
                 : 0
            }).ToListAsync();

            return Ok(result);
        }


        //-----------------------------------------------------------------------------------------------------------------

        [HttpGet("Categories")]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategories()
        {
            return await _context.Categories
                .Select(c => new CategoryDto
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName
                }).ToListAsync();
        }


        //-----------------------------------------------------------------------------------------------------------------

        [HttpGet("AllProducts")]
        public async Task<ActionResult<IEnumerable<ProductSimpleDto>>> GetAllProducts()
        {
            return await _context.Products
                .Include(p => p.MainStock)
                .Select(p => new ProductSimpleDto
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    CurrentQuantity = p.MainStock.CurrentQuantity ?? 0,
                    Unit = "وحدة"
                }).ToListAsync();
        }
    }
}
