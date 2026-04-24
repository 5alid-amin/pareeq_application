namespace bareeq.DTOs.Accountant
{
    public record PayrollSummaryDto(
         decimal TotalSalaries,
         decimal TotalBonuses,
         decimal TotalDeductions,
         decimal TotalLoans
     );


    public record MonthlyEmployeeReportDto(
        int EmployeeId,
        string EmployeeName,
        decimal BaseSalary,
        decimal TotalBonuses,
        decimal TotalDeductions,
        decimal TotalLoans,
        decimal NetSalary,
        string Date 
    );


    public record PayrollDetailDto(
        string EmployeeName,
        decimal Amount,
        DateTime Date,
        string Notes
    );
}
