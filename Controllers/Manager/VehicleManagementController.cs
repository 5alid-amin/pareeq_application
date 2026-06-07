using Azure.Core;
using bareeq.DTOs.Inventory;
using bareeq.DTOs.Manager;
using bareeq.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using bareeq.Data.Representative;

namespace YourProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VehicleManagementController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VehicleManagementController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<VehicleListResponseDto>> GetAll([FromQuery] string? status)
        {
            IQueryable<Vehicle> query = _context.Vehicles.Include(v => v.Employees);

            var stats = await _context.Vehicles
                .GroupBy(v => 1) 
                .Select(g => new
                {
                    Total = g.Count(),
                    Active = g.Count(v => v.Status == "نشطة"),
                    Inactive = g.Count(v => v.Status == "متوقفة")
                })
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(status) && status != "الكل")
            {
                query = query.Where(v => v.Status == status);
            }

            var vehiclesList = await query
                .Select(v => new VehicleSummaryDto
                {
                    VehicleId = v.VehicleId,
                    VehicleName = v.VehicleName,
                    PlateNumber = v.PlateNumber,
                    Model = v.Model,
                    Status = v.Status,
                   
                    RepresentativeName = v.Employees
                    .Where(e => e.JobTitle == "مندوب")
                    .Select(e => e.FullName)
                    .FirstOrDefault() ?? "غير معين",

                                    DriverName = v.Employees
                    .Where(e => e.JobTitle == "سواق")
                    .Select(e => e.FullName)
                    .FirstOrDefault() ?? "غير معين"
                })
                .ToListAsync();

      
            var response = new VehicleListResponseDto
            {
                Vehicles = vehiclesList,
                TotalCount = stats?.Total ?? 0,
                ActiveCount = stats?.Active ?? 0,
                InactiveCount = stats?.Inactive ?? 0
            };

            return Ok(response);
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<VehicleDetailsDto>> GetById(int id)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.Employees)
                .FirstOrDefaultAsync(v => v.VehicleId == id);

            if (vehicle == null) return NotFound("المركبة غير موجودة");

            var dto = new VehicleDetailsDto
            {
                VehicleId = vehicle.VehicleId,
                VehicleName = vehicle.VehicleName,
                PlateNumber = vehicle.PlateNumber,
                Model = vehicle.Model,
                Status = vehicle.Status,
                RepresentativeName = "اسم المندوب من الـ Employees",
                DriverName = "اسم السائق"
            };

            return Ok(dto);
        }

        //[HttpPost]
        //public async Task<ActionResult> Create(SaveVehicleDto dto)
        //{
        //    var vehicle = new Vehicle
        //    {
        //        VehicleName = dto.VehicleName,
        //        PlateNumber = dto.PlateNumber,
        //        Model = dto.Model,
        //        Status = dto.Status ?? "متوقفة"
                
        //    };

        //    _context.Vehicles.Add(vehicle); 
        //    await _context.SaveChangesAsync();

        //    return Ok(new { message = "تمت الإضافة بنجاح", id = vehicle.VehicleId });
        //}


        [HttpPost]
        public async Task<ActionResult> Create(SaveVehicleDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var vehicle = new Vehicle
                {
                    VehicleName = dto.VehicleName,
                    PlateNumber = dto.PlateNumber,
                    Model = dto.Model,
                    Status = dto.Status ?? "متوقفة"
                };

                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();

                var rep = await _context.Employees.FindAsync(dto.RepresentativeId);
                if (rep != null)
                {
                    rep.CurrentVehicle = vehicle.VehicleId;
                }

                var driver = await _context.Employees.FindAsync(dto.DriverId);
                if (driver != null)
                {
                    driver.CurrentVehicle = vehicle.VehicleId;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new { message = "تمت الإضافة والربط بنجاح", id = vehicle.VehicleId });
            }
            catch (Exception ex)
            {
                // لو حصل أي خطأ في أي خطوة، بنرجع كل حاجة زي ما كانت
                await transaction.RollbackAsync();
                return StatusCode(500, "حدث خطأ أثناء الإضافة: " + ex.Message);
            }
        }





        // 4. تحديث مركبة (تعديل وقتي لأي خانة)
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, SaveVehicleDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. التأكد من وجود المركبة
                var vehicle = await _context.Vehicles.FindAsync(id);
                if (vehicle == null) return NotFound();

                // تحديث بيانات المركبة الأساسية
                vehicle.VehicleName = dto.VehicleName;
                vehicle.PlateNumber = dto.PlateNumber;
                vehicle.Model = dto.Model;
                vehicle.Status = dto.Status;

                // 2. إزالة المركبة من أي موظف (مندوب أو سائق) مرتبط بها حالياً
                var currentStaff = await _context.Employees
                    .Where(e => e.CurrentVehicle == id)
                    .ToListAsync();

                foreach (var staff in currentStaff)
                {
                    staff.CurrentVehicle = null;
                }

                // 3. تعيين المركبة للمندوب الجديد
                if (dto.RepresentativeId.HasValue)
                {
                    var newRep = await _context.Employees.FindAsync(dto.RepresentativeId.Value);
                    if (newRep != null)
                    {
                        newRep.CurrentVehicle = id;
                    }
                }

                // 4. تعيين المركبة للسائق الجديد
                if (dto.DriverId.HasValue)
                {
                    var newDriver = await _context.Employees.FindAsync(dto.DriverId.Value);
                    if (newDriver != null)
                    {
                        newDriver.CurrentVehicle = id;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "تم التحديث بنجاح" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "حدث خطأ: " + ex.Message);
            }
        }

        // 5. حذف المركبة
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null) return NotFound();

            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync();

            return Ok(new { message = "تم الحذف بنجاح" });
        }

        // 6. ميثود مساعدة لجلب قائمة المناديب (لـ Dropdown)
        [HttpGet("helpers/representatives")]
        public async Task<ActionResult> GetRepresentatives()
        {
            var reps = await _context.Employees
                .Select(e => new { e.EmployeeId, e.FullName, e.JobTitle })
                .Where(e => e.JobTitle == "مندوب")
                .ToListAsync();
            return Ok(reps);
        }
        [HttpGet("helpers/Drivers")]
        public async Task<ActionResult> GetDrivers()
        {
            var reps = await _context.Employees
                .Select(e => new { e.EmployeeId, e.FullName, e.JobTitle })
                .Where(e => e.JobTitle == "سواق")
                .ToListAsync();
            return Ok(reps);
        }
    }
}