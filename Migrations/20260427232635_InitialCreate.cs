using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace bareeq.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Fin");

            migrationBuilder.EnsureSchema(
                name: "Inv");

            migrationBuilder.EnsureSchema(
                name: "Car");

            migrationBuilder.EnsureSchema(
                name: "Auth");

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "Inv",
                columns: table => new
                {
                    CategoryID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Categori__19093A2BDA1CC04F", x => x.CategoryID);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseCategories",
                schema: "Fin",
                columns: table => new
                {
                    CategoryID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ExpenseC__19093A2B9CD96B80", x => x.CategoryID);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "Auth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    AvatarUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(getdate())"),
                    LastLogin = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Users__3214EC070AB03021", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Vehicles",
                schema: "Car",
                columns: table => new
                {
                    VehicleID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlateNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VehicleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nchar(50)", fixedLength: true, maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Vehicles__476B54B21CBB6A51", x => x.VehicleID);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                schema: "Inv",
                columns: table => new
                {
                    ProductID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoryID = table.Column<int>(type: "int", nullable: false),
                    PurchasePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    SalePrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    Barcode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MinThresholdMainStock = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    MinThresholdVehicle = table.Column<int>(type: "int", nullable: true, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Products__B40CC6EDBEC4815D", x => x.ProductID);
                    table.ForeignKey(
                        name: "FK_Products_Categories",
                        column: x => x.CategoryID,
                        principalSchema: "Inv",
                        principalTable: "Categories",
                        principalColumn: "CategoryID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                schema: "Fin",
                columns: table => new
                {
                    EmployeeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    JobTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    CurrentVehicle = table.Column<int>(type: "int", nullable: true),
                    IsManualPayroll = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Employee__7AD04FF108CD9AEA", x => x.EmployeeID);
                    table.ForeignKey(
                        name: "FK_Employees_Vehicles",
                        column: x => x.CurrentVehicle,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "Expenses",
                schema: "Fin",
                columns: table => new
                {
                    ExpenseID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryID = table.Column<int>(type: "int", nullable: false),
                    VehicleID = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Statement = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Expenses__1445CFF371D1E2E9", x => x.ExpenseID);
                    table.ForeignKey(
                        name: "FK_Expenses_Categories",
                        column: x => x.CategoryID,
                        principalSchema: "Fin",
                        principalTable: "ExpenseCategories",
                        principalColumn: "CategoryID");
                    table.ForeignKey(
                        name: "FK_Expenses_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                schema: "Car",
                columns: table => new
                {
                    InvoiceID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RepID = table.Column<int>(type: "int", nullable: true),
                    VehicleID = table.Column<int>(type: "int", nullable: true),
                    InvoiceDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true, defaultValue: 0m),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Invoices__D796AAD5BDB12ABC", x => x.InvoiceID);
                    table.ForeignKey(
                        name: "FK_Invoices_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                schema: "Inv",
                columns: table => new
                {
                    TransactionID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TransactionCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    BalanceBefore = table.Column<int>(type: "int", nullable: false),
                    BalanceAfter = table.Column<int>(type: "int", nullable: false),
                    VehicleID = table.Column<int>(type: "int", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Inventor__55433A4B61B723BF", x => x.TransactionID);
                    table.ForeignKey(
                        name: "FK_Transactions_Products",
                        column: x => x.ProductID,
                        principalSchema: "Inv",
                        principalTable: "Products",
                        principalColumn: "ProductID");
                    table.ForeignKey(
                        name: "FK_Transactions_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "MainStock",
                schema: "Inv",
                columns: table => new
                {
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    CurrentQuantity = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    LastUpdated = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__MainStoc__B40CC6EDF3FBED26", x => x.ProductID);
                    table.ForeignKey(
                        name: "FK_MainStock_Products",
                        column: x => x.ProductID,
                        principalSchema: "Inv",
                        principalTable: "Products",
                        principalColumn: "ProductID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefillRequests",
                schema: "Car",
                columns: table => new
                {
                    RequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    VehicleID = table.Column<int>(type: "int", nullable: false),
                    RepID = table.Column<int>(type: "int", nullable: false),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    CurrentQuantityInVehicle = table.Column<int>(type: "int", nullable: false),
                    RequestDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Status = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    AdminNotes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RefillRe__33A8519A6D8B310E", x => x.RequestID);
                    table.ForeignKey(
                        name: "FK_RefillRequests_Products",
                        column: x => x.ProductID,
                        principalSchema: "Inv",
                        principalTable: "Products",
                        principalColumn: "ProductID");
                    table.ForeignKey(
                        name: "FK_RefillRequests_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "VehicleStock",
                schema: "Car",
                columns: table => new
                {
                    VehicleID = table.Column<int>(type: "int", nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    CurrentQuantity = table.Column<int>(type: "int", nullable: true, defaultValue: 0),
                    ProductStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleStock", x => new { x.VehicleID, x.ProductID });
                    table.ForeignKey(
                        name: "FK_VehicleStock_Products",
                        column: x => x.ProductID,
                        principalSchema: "Inv",
                        principalTable: "Products",
                        principalColumn: "ProductID");
                    table.ForeignKey(
                        name: "FK_VehicleStock_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "Bonuses",
                schema: "Fin",
                columns: table => new
                {
                    BonusID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Bonuses__8E554708B8D0126A", x => x.BonusID);
                    table.ForeignKey(
                        name: "FK_Bonuses_Employees",
                        column: x => x.EmployeeID,
                        principalSchema: "Fin",
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                });

            migrationBuilder.CreateTable(
                name: "Deductions",
                schema: "Fin",
                columns: table => new
                {
                    DeductionID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Deductio__E2604C77468CFF60", x => x.DeductionID);
                    table.ForeignKey(
                        name: "FK_Deductions_Employees",
                        column: x => x.EmployeeID,
                        principalSchema: "Fin",
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                });

            migrationBuilder.CreateTable(
                name: "Loans",
                schema: "Fin",
                columns: table => new
                {
                    LoanID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Loans__4F5AD43724DE3947", x => x.LoanID);
                    table.ForeignKey(
                        name: "FK_Loans_Employees",
                        column: x => x.EmployeeID,
                        principalSchema: "Fin",
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                });

            migrationBuilder.CreateTable(
                name: "Payroll",
                schema: "Fin",
                columns: table => new
                {
                    PayrollID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    FinalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PaymentDate = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Payroll__99DFC69233C34357", x => x.PayrollID);
                    table.ForeignKey(
                        name: "FK_Payroll_Employees",
                        column: x => x.EmployeeID,
                        principalSchema: "Fin",
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                });

            migrationBuilder.CreateTable(
                name: "RevenueReceipts",
                schema: "Fin",
                columns: table => new
                {
                    ReceiptID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeID = table.Column<int>(type: "int", nullable: false),
                    VehicleID = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime", nullable: true, defaultValueSql: "(getdate())"),
                    Statement = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__RevenueR__CC08C400A101BC4E", x => x.ReceiptID);
                    table.ForeignKey(
                        name: "FK_Revenue_Employees",
                        column: x => x.EmployeeID,
                        principalSchema: "Fin",
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                    table.ForeignKey(
                        name: "FK_Revenue_Vehicles",
                        column: x => x.VehicleID,
                        principalSchema: "Car",
                        principalTable: "Vehicles",
                        principalColumn: "VehicleID");
                });

            migrationBuilder.CreateTable(
                name: "InvoiceItems",
                schema: "Car",
                columns: table => new
                {
                    InvoiceItemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceID = table.Column<int>(type: "int", nullable: false),
                    ProductID = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SubTotal = table.Column<decimal>(type: "decimal(29,2)", nullable: true, computedColumnSql: "([Quantity]*[UnitPrice])", stored: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__InvoiceI__478FE0FC10F11193", x => x.InvoiceItemID);
                    table.ForeignKey(
                        name: "FK_InvoiceItems_Invoices",
                        column: x => x.InvoiceID,
                        principalSchema: "Car",
                        principalTable: "Invoices",
                        principalColumn: "InvoiceID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvoiceItems_Products",
                        column: x => x.ProductID,
                        principalSchema: "Inv",
                        principalTable: "Products",
                        principalColumn: "ProductID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bonuses_EmployeeID",
                schema: "Fin",
                table: "Bonuses",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_Deductions_EmployeeID",
                schema: "Fin",
                table: "Deductions",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_CurrentVehicle",
                schema: "Fin",
                table: "Employees",
                column: "CurrentVehicle");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_CategoryID",
                schema: "Fin",
                table: "Expenses",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_VehicleID",
                schema: "Fin",
                table: "Expenses",
                column: "VehicleID");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_ProductID",
                schema: "Inv",
                table: "InventoryTransactions",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_VehicleID",
                schema: "Inv",
                table: "InventoryTransactions",
                column: "VehicleID");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceItems_InvoiceID",
                schema: "Car",
                table: "InvoiceItems",
                column: "InvoiceID");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceItems_ProductID",
                schema: "Car",
                table: "InvoiceItems",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_VehicleID",
                schema: "Car",
                table: "Invoices",
                column: "VehicleID");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_EmployeeID",
                schema: "Fin",
                table: "Loans",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_Payroll_EmployeeID",
                schema: "Fin",
                table: "Payroll",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryID",
                schema: "Inv",
                table: "Products",
                column: "CategoryID");

            migrationBuilder.CreateIndex(
                name: "IX_RefillRequests_ProductID",
                schema: "Car",
                table: "RefillRequests",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_RefillRequests_VehicleID",
                schema: "Car",
                table: "RefillRequests",
                column: "VehicleID");

            migrationBuilder.CreateIndex(
                name: "IX_RevenueReceipts_EmployeeID",
                schema: "Fin",
                table: "RevenueReceipts",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_RevenueReceipts_VehicleID",
                schema: "Fin",
                table: "RevenueReceipts",
                column: "VehicleID");

            migrationBuilder.CreateIndex(
                name: "UQ_Users_Email",
                schema: "Auth",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VehicleStock_ProductID",
                schema: "Car",
                table: "VehicleStock",
                column: "ProductID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bonuses",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "Deductions",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "Expenses",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "InventoryTransactions",
                schema: "Inv");

            migrationBuilder.DropTable(
                name: "InvoiceItems",
                schema: "Car");

            migrationBuilder.DropTable(
                name: "Loans",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "MainStock",
                schema: "Inv");

            migrationBuilder.DropTable(
                name: "Payroll",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "RefillRequests",
                schema: "Car");

            migrationBuilder.DropTable(
                name: "RevenueReceipts",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "Auth");

            migrationBuilder.DropTable(
                name: "VehicleStock",
                schema: "Car");

            migrationBuilder.DropTable(
                name: "ExpenseCategories",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "Invoices",
                schema: "Car");

            migrationBuilder.DropTable(
                name: "Employees",
                schema: "Fin");

            migrationBuilder.DropTable(
                name: "Products",
                schema: "Inv");

            migrationBuilder.DropTable(
                name: "Vehicles",
                schema: "Car");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "Inv");
        }
    }
}
