namespace bareeq.DTOs.Manager
{
    // 1. تعريف الرتب الوظيفية
    public enum UserRole
    {
        Admin = 1,          // مدير
        Accountant = 2,     // محاسب
        WarehouseManager = 3, // مدير مخزن
        Representative = 4   // مندوب
    }

    // 2. DTO لعرض البيانات في الكروت (Frontend Display)
    public class UserDisplayDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string RoleName { get; set; } // نص الدور (مدير، محاسب...)
        public int RoleValue { get; set; }   // رقم الدور (1, 2, 3...)
        public string AvatarUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    // 3. DTO لإنشاء مستخدم جديد (Create User)
    public class CreateUserDto
    {
        public int EmployeeId { get; set; } // الربط مع جدول الموظفين
        public string Email { get; set; }
        public string Password { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; } = true;
        public string? AvatarUrl { get; set; } // أو IFormFile لو هترفع ملف فعلي
    }

    // 4. DTO لتحديث البيانات (Update User)
    public class UpdateUserDto
    {
        public string Email { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }
        public string? AvatarUrl { get; set; }
    }
}
