using bareeq.DTOs.Inventory;
using bareeq.Models;
using bareeq.Models.Inventory;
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

            // بنفتح Transaction عشان نضمن إن لو منتج واحد فشل، العملية كلها تتلغي
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var item in supplyItems)
                {
                    // 1. نجيب سجل المخزن الحالي للمنتج
                    var stock = await _context.MainStocks
                        .FirstOrDefaultAsync(s => s.ProductId == item.ProductId);

                    if (stock == null) continue;

                    int oldQuantity = stock.CurrentQuantity ?? 0 ;
                    int newQuantity = oldQuantity + item.AddedQuantity;

                    // 2. تحديث الكمية في المخزن الرئيسي
                    stock.CurrentQuantity = newQuantity;
                    stock.LastUpdated = DateTime.Now;

                    // 3. تسجيل "حركة مخزنية" في جدول الـ Transactions للـ Audit Trail
                    var invTransaction = new InventoryTransaction
                    {
                        ProductId = item.ProductId,
                        TransactionType = "تزويد", // أو "Supply"
                        Quantity = item.AddedQuantity,
                        BalanceBefore = oldQuantity,
                        BalanceAfter = newQuantity,
                        CreatedDate = DateTime.Now,
                        Notes = item.Notes
                    };

                    _context.InventoryTransactions.Add(invTransaction);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync(); // تنفيذ كل التغييرات

                return Ok(new { message = "تم تحديث المخزن بنجاح وتسجيل الحركات" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(); // إلغاء كل شيء في حالة الخطأ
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

            // 1. فلترة الكمية الأقل من حد الأمان (مع التعامل مع الـ null)
            query = query.Where(p => (p.MainStock.CurrentQuantity ?? 0) < (p.MinThresholdMainStock ?? 0));

            // 2. فلترة بالاسم
            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search));

            // 3. فلترة بالقسم
            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            var result = await query.Select(p => new LowStockProductDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                CurrentQuantity = p.MainStock.CurrentQuantity ?? 0,
                MinThreshold = p.MinThresholdMainStock ?? 0,
                // الحساب هنا بيتم بره Math.Round الأول عشان EF يترجمها صح لـ SQL
                // وبنعمل Cast لكل طرف لـ decimal عشان النسبة تطلع صح مش 0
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
            // بنجيب البيانات الأساسية اللي محتاجها الـ Dropdown والكارت فقط لتوفير الأداء
            return await _context.Products
                .Include(p => p.MainStock)
                .Select(p => new ProductSimpleDto
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    CurrentQuantity = p.MainStock.CurrentQuantity ?? 0,
                    Unit = "وحدة" // ممكن تخليها ديناميكية لو عندك حقل الوحدة في الموديل
                }).ToListAsync();
        }
    }
}
