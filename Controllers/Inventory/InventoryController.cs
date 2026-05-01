using bareeq.DTOs.Inventory;
using bareeq.Models;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Controllers.Inventory
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryController: ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] string? name, [FromQuery] int? categoryId, [FromQuery] string? status)
        {
            // 1. نجهز الـ Query الأساسية مع الـ Includes
            IQueryable<Product> query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.MainStock);

            // 2. تطبيق الفلاتر (IQueryable Logic)
            if (!string.IsNullOrEmpty(name))
                query = query.Where(p => p.ProductName.Contains(name) || p.Barcode.Contains(name));

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            // 3. جلب البيانات للذاكرة عشان نحسب الـ Status (لأنه Logic معتمد على مقارنة حقلين)
            var productsList = await query.ToListAsync();

            var result = productsList.Select(p => new ProductResponseDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                CategoryName = p.Category?.CategoryName,
                Barcode = p.Barcode,
                PurchasePrice = p.PurchasePrice,
                SalePrice = p.SalePrice,
                CurrentQuantity = p.MainStock?.CurrentQuantity ?? 0,
                MinThreshold = p.MinThresholdMainStock ?? 0,
                Status = (p.MainStock?.CurrentQuantity <= p.MinThresholdMainStock) ? "منخفض" : "جيد"
            }).AsQueryable();

            // 4. فلترة الـ Status بعد الحساب
            if (!string.IsNullOrEmpty(status))
                result = result.Where(r => r.Status == status);

            // 5. حساب الإحصائيات (Summary)
            var summary = new InventorySummaryDto
            {
                TotalProducts = productsList.Count,
                GoodStockCount = result.Count(x => x.Status == "جيد"),
                LowStockCount = result.Count(x => x.Status == "منخفض")
            };

            return Ok(new { Summary = summary, Data = result.ToList() });
        }

        [HttpPost]
        public async Task<IActionResult> AddProduct([FromBody] CreateProductDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. إضافة المنتج
                var product = new Product
                {
                    ProductName = dto.ProductName,
                    CategoryId = dto.CategoryId,
                    Barcode = dto.Barcode,
                    PurchasePrice = dto.PurchasePrice,
                    SalePrice = dto.SalePrice,
                    MinThresholdMainStock = dto.MinThresholdMainStock,
                    MinThresholdVehicle = dto.MinThresholdVehicle
                };
                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                // 2. إضافة رصيد في الـ MainStock
                var mainStock = new MainStock
                {
                    ProductId = product.ProductId,
                    CurrentQuantity = dto.InitialQuantity,
                    LastUpdated = DateTime.Now
                };
                _context.MainStocks.Add(mainStock);

                // 3. تسجيل أول حركة مخزنية (InventoryTransaction)
                if(dto.InitialQuantity > 0)
                {
                    var invTransaction = new InventoryTransaction
                    {
                        //TransactionCode = "INIT-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper(),
                        ProductId = product.ProductId,
                        TransactionType = "تزويد",
                        Quantity = dto.InitialQuantity,
                        BalanceBefore = 0,
                        BalanceAfter = dto.InitialQuantity,
                        CreatedDate = DateTime.Now,
                        Notes = "إضافة صنف جديد (رصيد اول المده)"
                    };
                    _context.InventoryTransactions.Add(invTransaction);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم إضافة المنتج بنجاح" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest("حدث خطأ أثناء الإضافة: " + ex.Message);
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] CreateProductDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            product.ProductName = dto.ProductName;
            product.CategoryId = dto.CategoryId;
            product.Barcode = dto.Barcode;
            product.PurchasePrice = dto.PurchasePrice;
            product.SalePrice = dto.SalePrice;
            product.MinThresholdMainStock = dto.MinThresholdMainStock;

            await _context.SaveChangesAsync();
            return Ok(new { message = "تم التعديل بنجاح" });
        }

        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories() =>
        Ok(await _context.Categories.Select(c => new CategoryDto { CategoryId= c.CategoryId, CategoryName = c.CategoryName }).ToListAsync());



        [HttpPost("categories")]
        public async Task<IActionResult> AddCategory([FromBody] CategoryDto dto)
        {
            _context.Categories.Add(new Category { CategoryName = dto.CategoryName });
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPut("categories")]
        public async Task<IActionResult> UpdateCategory([FromBody] CategoryDto dto)
        {
            var category = await _context.Categories.FindAsync(dto.CategoryId);
            if (category == null) return NotFound();

            category.CategoryName = dto.CategoryName;
            await _context.SaveChangesAsync();
            return Ok();
        }
    }
}
