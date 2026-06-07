using bareeq.Data;
using bareeq.Data.Accountant;
using bareeq_test.DTOs.YourProject.DTOs;
using bareeq_test.DTOs.YourProject.DTOs.bareeq_test.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq_test.Controllers.Accountant
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExpenseController : ControllerBase
    {
        private readonly ApplicationDbContext _context;


        //----------------------------------------------------
        public ExpenseController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        [Route("[action]")]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search,
            [FromQuery] int? day,
            [FromQuery] int? month,
            [FromQuery] int? year,
            [FromQuery] int pageNumber = 1,//pagination
            [FromQuery] int pageSize = 10)//pagination
        {
            var query = _context.Expenses
                .Include(e => e.Category)
                .Include(e => e.Vehicle)
                .AsQueryable();

            if (day.HasValue)query = query.Where(e => e.Date.Value.Day == day);
            if (month.HasValue)query = query.Where(e => e.Date.Value.Month == month);
            if (year.HasValue)query = query.Where(e => e.Date.Value.Year == year);
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(e => e.Statement.Contains(search) ||e.Category.CategoryName.Contains(search)|| e.Vehicle.PlateNumber.Contains(search));
            }


            var totalAmount = await query.SumAsync(e => e.Amount);
            var totalRecords = await query.CountAsync();//pagination


            var results = await query
                .OrderByDescending(e => e.Date) 
                .Skip((pageNumber - 1) * pageSize)//pagination
                .Take(pageSize)//pagination
                .Select(e => new ExpenseReadDto
                {
                    Id = e.ExpenseId,
                    CategoryName = e.Category.CategoryName,
                    VehiclePlate = e.Vehicle != null ? e.Vehicle.PlateNumber : "بدون عربية",
                    Amount = e.Amount,
                    Date = e.Date ?? DateTime.Now,
                    Statement = e.Statement
                })
                .ToListAsync();

            return Ok(new
            {
                data = results,
                totalAmount,
                totalRecords,
                pageNumber,
                pageSize
            });
        }

        //----------------------------------------------------

        [HttpPost]
        [Route("[action]")]
        public async Task<IActionResult> CreateCategory(CategoryCreateDto dto) 
        {
            if (dto == null || string.IsNullOrEmpty(dto.CategoryName))
                return BadRequest("اسم التصنيف مطلوب");

            var category = new ExpenseCategory
            {
                CategoryName = dto.CategoryName
            };

            await _context.ExpenseCategories.AddAsync(category);
            await _context.SaveChangesAsync();

            return Ok(); 
        }
        //----------------------------------------------------
        [HttpPost]
        [Route("[action]")]
        public async Task<IActionResult> Create([FromBody] ExpenseCreateUpdateDto dto)
        {
            var expense = new Expense
            {
                CategoryId = dto.CategoryId,
                VehicleId = dto.VehicleId,
                Amount = dto.Amount,
                Date = dto.Date,
                Statement = dto.Statement
            };

            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();
            return Ok();
        }

        //----------------------------------------------------
        [HttpPut]
        [Route("[action]")]
        public async Task<IActionResult> Update(int id, [FromBody] ExpenseCreateUpdateDto dto)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            expense.CategoryId = dto.CategoryId;
            expense.VehicleId = dto.VehicleId;
            expense.Amount = dto.Amount;
            expense.Date = dto.Date;
            expense.Statement = dto.Statement;

            await _context.SaveChangesAsync();
            return Ok();
        }
        //----------------------------------------------------
        [HttpDelete]
        [Route("[action]")]
        public async Task<IActionResult> Delete(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();
            return Ok();
        }
        //----------------------------------------------------
        [HttpGet("GetLookupData")]
        public async Task<IActionResult> GetLookupData()
        {
            var employees = await _context.ExpenseCategories
                .Select(e => new { e.CategoryId, e.CategoryName })
                .ToListAsync();

            var vehicles = await _context.Vehicles
                 .Where(ahmed => ahmed.Status == "نشطة")
                .Select(v => new { v.VehicleId, v.VehicleName })
                .ToListAsync();

            return Ok(new { employees, vehicles });
        }
    }
}
