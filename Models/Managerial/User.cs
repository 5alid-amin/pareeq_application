using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace bareeq.Models.Managerial;

public partial class User
{
    public int Id { get; set; }

    //public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public int Role { get; set; }

    public string? AvatarUrl { get; set; }

    public bool IsActive { get; set; }
    public int EmployeeId { get; set; }//جديد ده

    public DateTime CreatedAt { get; set; }

    public DateTime? LastLogin { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual Employee Employee { get; set; }
}
