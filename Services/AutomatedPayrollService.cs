using bareeq.Data;
using bareeq.Data.Accountant;
using Microsoft.EntityFrameworkCore;

public class AutomatedPayrollService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AutomatedPayrollService> _logger;

    public AutomatedPayrollService(IServiceProvider serviceProvider, ILogger<AutomatedPayrollService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("خدمة الرواتب التلقائية بدأت تعمل...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                    
                    var autoEmployees = await context.Employees
                        .Where(e => !e.IsManualPayroll)
                        .ToListAsync();

                    foreach (var emp in autoEmployees)
                    {
                        var lastPayroll = await context.Payrolls
                            .Where(p => p.EmployeeId == emp.EmployeeId)
                            .OrderByDescending(p => p.PaymentDate)
                            .FirstOrDefaultAsync();

                        
                        if (lastPayroll == null || (DateTime.Now - lastPayroll.PaymentDate.Value).TotalDays >= 30)
                        {
                            var newPayroll = new Payroll
                            {
                                EmployeeId = emp.EmployeeId,
                                BaseSalary = emp.BaseSalary ?? 0, 
                                PaymentDate = DateTime.Now
                            };

                            context.Payrolls.Add(newPayroll);
                            _logger.LogInformation($"تم إضافة مرتب تلقائي للموظف: {emp.FullName}");
                        }
                    }

                    await context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "حدث خطأ أثناء معالجة الرواتب التلقائية.");
            }

            // الانتظار لمدة 24 ساعة قبل الفحص التالي
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}