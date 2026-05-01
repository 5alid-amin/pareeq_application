using Azure.Core;
using bareeq.DTOs.Inventory;
using bareeq.DTOs.Manager;
using bareeq.Models;
using bareeq.Models.Car;
using bareeq.Models.Inventory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            // 1. نبدأ بـ IQueryable عشان نجهز الاستعلام بدون تنفيذه فوراً
            IQueryable<Vehicle> query = _context.Vehicles.Include(v => v.Employees);

            // 2. حساب الإحصائيات من الداتابيز مباشرة (قبل الفلترة)
            var stats = await _context.Vehicles
                .GroupBy(v => 1) // تجميع وهمي لحساب الكل في خطوة واحدة
                .Select(g => new
                {
                    Total = g.Count(),
                    Active = g.Count(v => v.Status == "نشطة"),
                    Inactive = g.Count(v => v.Status == "متوقفة")
                })
                .FirstOrDefaultAsync();

            // 3. تطبيق الفلترة لو المستخدم طلب حالة معينة
            if (!string.IsNullOrEmpty(status) && status != "الكل")
            {
                query = query.Where(v => v.Status == status);
            }

            // 4. تنفيذ الاستعلام وتحويله لـ DTO
            var vehiclesList = await query
                .Select(v => new VehicleSummaryDto
                {
                    VehicleId = v.VehicleId,
                    VehicleName = v.VehicleName,
                    PlateNumber = v.PlateNumber,
                    Model = v.Model,
                    Status = v.Status,
                    // بناءً على الموديل في الصورة image_387de5.png، بنجيب بيانات الموظفين المرتبطين
                    RepresentativeName = v.Employees
                    .Where(e => e.JobTitle == "مندوب") // فلترة بناءً على العمود الجديد
                    .Select(e => e.FullName)
                    .FirstOrDefault() ?? "غير معين",

                                    DriverName = v.Employees
                    .Where(e => e.JobTitle == "سواق")
                    .Select(e => e.FullName)
                    .FirstOrDefault() ?? "غير معين"
                })
                .ToListAsync();

            // 5. تجميع الرد النهائي
            var response = new VehicleListResponseDto
            {
                Vehicles = vehiclesList,
                TotalCount = stats?.Total ?? 0,
                ActiveCount = stats?.Active ?? 0,
                InactiveCount = stats?.Inactive ?? 0
            };

            return Ok(response);
        }

        // 2. جلب تفاصيل عربية واحدة (للمودال)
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

        //// 3. إضافة مركبة جديدة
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
            // 1. نبدأ Transaction عشان نضمن إن كل العمليات تتم بنجاح مع بعض
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 2. إنشاء كائن المركبة الجديد وحفظه مبدئياً
                var vehicle = new Vehicle
                {
                    VehicleName = dto.VehicleName,
                    PlateNumber = dto.PlateNumber,
                    Model = dto.Model,
                    Status = dto.Status ?? "متوقفة"
                };

                _context.Vehicles.Add(vehicle);
                // بنعمل SaveChanges هنا عشان الـ Database تولد الـ VehicleId 
                await _context.SaveChangesAsync();

                // 3. ربط المندوب بالمركبة الجديدة (باستخدام الـ ID اللي لسه طالع)
                var rep = await _context.Employees.FindAsync(dto.RepresentativeId);
                if (rep != null)
                {
                    rep.CurrentVehicle = vehicle.VehicleId;
                }

                // 4. ربط السائق بالمركبة الجديدة
                var driver = await _context.Employees.FindAsync(dto.DriverId);
                if (driver != null)
                {
                    driver.CurrentVehicle = vehicle.VehicleId;
                }

                // 5. حفظ التغييرات النهائية للموظفين
                await _context.SaveChangesAsync();

                // 6. تثبيت العملية في قاعدة البيانات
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