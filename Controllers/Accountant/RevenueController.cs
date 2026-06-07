using bareeq.DTOs.Accountant;
using bareeq.Data;
using bareeq.Data.Accountant;
//  using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bareeq_test.Controllers.Accountant
{
    [Route("api/[controller]")]
    [ApiController]
    public class RevenueController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public RevenueController(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------------

        [HttpGet]
        [Route("[action]")]
        public async Task<IActionResult> GetAll(
          [FromQuery] string? search,
          [FromQuery] int? day,
          [FromQuery] int? month,
          [FromQuery] int? year,
          [FromQuery] int pageNumber = 1,
          [FromQuery] int pageSize = 10)
        {
           var query = _context.RevenueReceipts
                .Include(r => r.Employee)
                .Include(r => r.Vehicle)
                .AsQueryable();
            if(day.HasValue) query = query.Where(r => r.Date.Value.Day == day);
            if (month.HasValue) query = query.Where(r => r.Date.Value.Month == month);
            if (year.HasValue) query = query.Where(r => r.Date.Value.Year == year);
            if (search != null)
            {
                query = query.Where(r =>
                    r.Employee.FullName.Contains(search) ||
                    r.Vehicle.PlateNumber.Contains(search) ||
                    r.Statement.Contains(search));
            }

            var totalAmount = await query.SumAsync(e => e.Amount);
            var totalRecords = await query.CountAsync();

   
            var results = await query
                .OrderByDescending(e => e.Date)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new RevenueReadDto
            {
                ReceiptId = r.ReceiptId,
                Date = r.Date.Value,
                EmployeeName = r.Employee.FullName,
                VehiclePlate = r.Vehicle.PlateNumber,
                Statement = r.Statement,
                Amount = r.Amount
            }).ToListAsync();
            return Ok(new {
                data = results,
                total = totalAmount,
                totalRecords,
                pageNumber,
                pageSize
            });
        }


        //-------------------------------------------------------------------------------------------------------------

        [HttpPost]
        [Route("[action]")]
        public async Task<IActionResult> Create(RevenueCreateUpdateDto dto)
            {
            var revenue = new RevenueReceipt
            {
                EmployeeId = dto.EmployeeId,
                VehicleId = dto.VehicleId,
                Amount = dto.Amount,
                Date = dto.Date,
                Statement = dto.Statement,
            };

            _context.RevenueReceipts.Add(revenue);
            await _context.SaveChangesAsync();

            return Ok(new {message = "Created Successfully"} );
        }

        //-------------------------------------------------------------------------------------------------------------

        [HttpPut]
        [Route("[action]")]
        public async Task<IActionResult> Update(int id, RevenueCreateUpdateDto dto)
        {
            var revenue = await _context.RevenueReceipts.FindAsync(id);
            if (revenue == null) return NotFound();

            revenue.EmployeeId = dto.EmployeeId;
            revenue.VehicleId = dto.VehicleId;
            revenue.Amount = dto.Amount;
            revenue.Date = dto.Date;
            revenue.Statement = dto.Statement;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Updated Successfully"});
        }

        //-------------------------------------------------------------------------------------------------------------

        [HttpDelete]
        [Route("[action]")]
        public async Task<IActionResult> Delete(int id)
        {
            var revenue = await _context.RevenueReceipts.FindAsync(id);
            if (revenue == null) return NotFound();

            _context.RevenueReceipts.Remove(revenue);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Deleted Successfully"});
        }

        //-------------------------------------------------------------------------------------------------------------

        [HttpGet("GetLookupData")]
        public async Task<IActionResult> GetLookupData()
        {
            var employees = await _context.Employees
                .Where(e => e.JobTitle == "مندوب")
                .Select(e => new { e.EmployeeId, e.FullName })
                .ToListAsync();

            var vehicles = await _context.Vehicles
                .Where(ahmed => ahmed.Status == "نشطة")
                .Select(v => new { v.VehicleId, v.VehicleName })
                .ToListAsync();

            return Ok(new { employees, vehicles });
        }
    }
}
