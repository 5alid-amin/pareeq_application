using System;
using System.Collections.Generic;
using bareeq.Models.Accountant;
using bareeq.Models.Car;
using bareeq.Models.Inventory;
using bareeq.Models.Managerial;
using Microsoft.EntityFrameworkCore;

namespace bareeq.Models;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Bonuse> Bonuses { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Deduction> Deductions { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<Expense> Expenses { get; set; }

    public virtual DbSet<ExpenseCategory> ExpenseCategories { get; set; }

    public virtual DbSet<InventoryTransaction> InventoryTransactions { get; set; }

    public virtual DbSet<Invoice> Invoices { get; set; }

    public virtual DbSet<InvoiceItem> InvoiceItems { get; set; }

    public virtual DbSet<Loan> Loans { get; set; }

    public virtual DbSet<MainStock> MainStocks { get; set; }

    public virtual DbSet<Payroll> Payrolls { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<RefillRequest> RefillRequests { get; set; }

    public virtual DbSet<RevenueReceipt> RevenueReceipts { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Vehicle> Vehicles { get; set; }

    public virtual DbSet<VehicleStock> VehicleStocks { get; set; }

//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//        => optionsBuilder.UseSqlServer("Server=.;Database=bareeq;Trusted_Connection=True;TrustServerCertificate=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bonuse>(entity =>
        {
            entity.HasKey(e => e.BonusId).HasName("PK__Bonuses__8E554708B8D0126A");

            entity.ToTable("Bonuses", "Fin");

            entity.Property(e => e.BonusId).HasColumnName("BonusID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");

            entity.HasOne(d => d.Employee).WithMany(p => p.Bonuses)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bonuses_Employees");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__Categori__19093A2BDA1CC04F");

            entity.ToTable("Categories", "Inv");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CategoryName).HasMaxLength(100);
        });

        modelBuilder.Entity<Deduction>(entity =>
        {
            entity.HasKey(e => e.DeductionId).HasName("PK__Deductio__E2604C77468CFF60");

            entity.ToTable("Deductions", "Fin");

            entity.Property(e => e.DeductionId).HasColumnName("DeductionID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");

            entity.HasOne(d => d.Employee).WithMany(p => p.Deductions)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Deductions_Employees");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.EmployeeId).HasName("PK__Employee__7AD04FF108CD9AEA");

            entity.ToTable("Employees", "Fin");

            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");
            entity.Property(e => e.BaseSalary)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.JobTitle).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);

            entity.HasOne(d => d.CurrentVehicleNavigation)
     .WithMany(p => p.Employees)
     .HasForeignKey(d => d.CurrentVehicle)
     .HasPrincipalKey(p => p.VehicleId) // ضيف ده للتأكيد
     .HasConstraintName("FK_Employees_Vehicles");
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.ExpenseId).HasName("PK__Expenses__1445CFF371D1E2E9");

            entity.ToTable("Expenses", "Fin");

            entity.Property(e => e.ExpenseId).HasColumnName("ExpenseID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");

            entity.HasOne(d => d.Category).WithMany(p => p.Expenses)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Expenses_Categories");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.Expenses)
                .HasForeignKey(d => d.VehicleId)
                .HasConstraintName("FK_Expenses_Vehicles");
        });

        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__ExpenseC__19093A2B9CD96B80");

            entity.ToTable("ExpenseCategories", "Fin");

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CategoryName).HasMaxLength(100);
        });

        modelBuilder.Entity<InventoryTransaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId).HasName("PK__Inventor__55433A4B61B723BF");

            entity.ToTable("InventoryTransactions", "Inv");

            entity.Property(e => e.TransactionId).HasColumnName("TransactionID");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.TransactionType).HasMaxLength(50);
            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");

            entity.HasOne(d => d.Product).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Transactions_Products");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.InventoryTransactions)
                .HasForeignKey(d => d.VehicleId)
                .HasConstraintName("FK_Transactions_Vehicles");
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(e => e.InvoiceId).HasName("PK__Invoices__D796AAD5BDB12ABC");

            entity.ToTable("Invoices", "Car");

            entity.Property(e => e.InvoiceId).HasColumnName("InvoiceID");
            entity.Property(e => e.InvoiceDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.RepId).HasColumnName("RepID");
            entity.Property(e => e.TotalAmount)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.Invoices)
                .HasForeignKey(d => d.VehicleId)
                .HasConstraintName("FK_Invoices_Vehicles");
        });

        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.HasKey(e => e.InvoiceItemId).HasName("PK__InvoiceI__478FE0FC10F11193");

            entity.ToTable("InvoiceItems", "Car");

            entity.Property(e => e.InvoiceItemId).HasColumnName("InvoiceItemID");
            entity.Property(e => e.InvoiceId).HasColumnName("InvoiceID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.SubTotal)
                .HasComputedColumnSql("([Quantity]*[UnitPrice])", false)
                .HasColumnType("decimal(29, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Invoice).WithMany(p => p.InvoiceItems)
                .HasForeignKey(d => d.InvoiceId)
                .HasConstraintName("FK_InvoiceItems_Invoices");

            entity.HasOne(d => d.Product).WithMany(p => p.InvoiceItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InvoiceItems_Products");
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.HasKey(e => e.LoanId).HasName("PK__Loans__4F5AD43724DE3947");

            entity.ToTable("Loans", "Fin");

            entity.Property(e => e.LoanId).HasColumnName("LoanID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");

            entity.HasOne(d => d.Employee).WithMany(p => p.Loans)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Loans_Employees");
        });

        modelBuilder.Entity<MainStock>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("PK__MainStoc__B40CC6EDF3FBED26");

            entity.ToTable("MainStock", "Inv");

            entity.Property(e => e.ProductId)
                .ValueGeneratedNever()
                .HasColumnName("ProductID");
            entity.Property(e => e.CurrentQuantity).HasDefaultValue(0);
            entity.Property(e => e.LastUpdated)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Product).WithOne(p => p.MainStock)
                .HasForeignKey<MainStock>(d => d.ProductId)
                .HasConstraintName("FK_MainStock_Products");
        });

        modelBuilder.Entity<Payroll>(entity =>
        {
            entity.HasKey(e => e.PayrollId).HasName("PK__Payroll__99DFC69233C34357");

            entity.ToTable("Payroll", "Fin");

            entity.Property(e => e.PayrollId).HasColumnName("PayrollID");
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");
            entity.Property(e => e.BaseSalary).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.FinalAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PaymentDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Employee).WithMany(p => p.Payrolls)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payroll_Employees");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("PK__Products__B40CC6EDBEC4815D");

            entity.ToTable("Products", "Inv");

            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Barcode).HasMaxLength(50);
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.MinThresholdMainStock).HasDefaultValue(0);
            entity.Property(e => e.MinThresholdVehicle).HasDefaultValue(0);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.PurchasePrice)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SalePrice)
                .HasDefaultValue(0m)
                .HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .HasConstraintName("FK_Products_Categories");
        });

        modelBuilder.Entity<RefillRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId).HasName("PK__RefillRe__33A8519A6D8B310E");

            entity.ToTable("RefillRequests", "Car");

            entity.Property(e => e.RequestId).HasColumnName("RequestID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.RepId).HasColumnName("RepID");
            entity.Property(e => e.RequestDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Status).HasDefaultValue(0);
            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");

            entity.HasOne(d => d.Product).WithMany(p => p.RefillRequests)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RefillRequests_Products");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.RefillRequests)
                .HasForeignKey(d => d.VehicleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RefillRequests_Vehicles");
        });

        modelBuilder.Entity<RevenueReceipt>(entity =>
        {
            entity.HasKey(e => e.ReceiptId).HasName("PK__RevenueR__CC08C400A101BC4E");

            entity.ToTable("RevenueReceipts", "Fin");

            entity.Property(e => e.ReceiptId).HasColumnName("ReceiptID");
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EmployeeId).HasColumnName("EmployeeID");
            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");

            entity.HasOne(d => d.Employee).WithMany(p => p.RevenueReceipts)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Revenue_Employees");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.RevenueReceipts)
                .HasForeignKey(d => d.VehicleId)
                .HasConstraintName("FK_Revenue_Vehicles");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Users__3214EC070AB03021");

            entity.ToTable("Users", "Auth");

            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.EmployeeId).HasDefaultValueSql("EmployeeId");
            entity.Property(e => e.IsActive).HasDefaultValue(true);


            entity.HasOne(u => u.Employee)
                .WithMany() // أو WithOne() لو الموظف له حساب واحد فقط
                .HasForeignKey(u => u.EmployeeId)
                .HasPrincipalKey(e => e.EmployeeId); // الربط بالعمود المسمى EmployeeID في جدول الموظفين
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.HasKey(e => e.VehicleId).HasName("PK__Vehicles__476B54B21CBB6A51");

            entity.ToTable("Vehicles", "Car");

            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");
            entity.Property(e => e.Model).HasMaxLength(50);
            entity.Property(e => e.PlateNumber).HasMaxLength(20);
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .IsFixedLength();
            entity.Property(e => e.VehicleName).HasMaxLength(100);
        });

        modelBuilder.Entity<VehicleStock>(entity =>
        {
            entity.HasKey(e => new { e.VehicleId, e.ProductId });

            entity.ToTable("VehicleStock", "Car");

            entity.Property(e => e.VehicleId).HasColumnName("VehicleID");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.CurrentQuantity).HasDefaultValue(0);
            entity.Property(e => e.ProductStatus).HasMaxLength(50);

            entity.HasOne(d => d.Product).WithMany(p => p.VehicleStocks)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VehicleStock_Products");

            entity.HasOne(d => d.Vehicle).WithMany(p => p.VehicleStocks)
                .HasForeignKey(d => d.VehicleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VehicleStock_Vehicles");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
