using Employee.Grpc.Protos;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace Employee.Server.Services;

public class EmployeeGrpcService : EmployeeService.EmployeeServiceBase
{
    private readonly EmployeeStore _store;
    private readonly ILogger<EmployeeGrpcService> _logger;

    public EmployeeGrpcService(EmployeeStore store, ILogger<EmployeeGrpcService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public override Task<EmployeeResponse> CreateEmployee(CreateEmployeeRequest request, ServerCallContext context)
    {
        ValidateEmployee(request.Name, request.Family, request.NationalCode, request.BirthDate);

        if (_store.NationalCodeExists(request.NationalCode))
            throw new RpcException(new Status(StatusCode.AlreadyExists, "کد ملی تکراری است."));

        var employee = new Employee.Grpc.Protos.Employee
        {
            Name = request.Name,
            Family = request.Family,
            NationalCode = request.NationalCode,
            BirthDate = request.BirthDate
        };

        _store.Add(employee);
        _logger.LogInformation("Employee created: Id={Id}, NationalCode={Code}", employee.Id, employee.NationalCode);

        return Task.FromResult(new EmployeeResponse { Employee = employee });
    }

    public override Task<EmployeeResponse> GetEmployee(GetEmployeeRequest request, ServerCallContext context)
    {
        var employee = _store.GetById(request.Id)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "کارمند یافت نشد."));

        return Task.FromResult(new EmployeeResponse { Employee = employee });
    }

    public override Task<GetAllEmployeesResponse> GetAllEmployees(GetAllEmployeesRequest request, ServerCallContext context)
    {
        var response = new GetAllEmployeesResponse();
        response.Employees.AddRange(_store.GetAll());
        return Task.FromResult(response);
    }

    public override Task<EmployeeResponse> UpdateEmployee(UpdateEmployeeRequest request, ServerCallContext context)
    {
        var employee = request.Employee ?? throw new RpcException(new Status(StatusCode.InvalidArgument, "داده کارمند ارسال نشده است."));

        ValidateEmployee(employee.Name, employee.Family, employee.NationalCode, employee.BirthDate);

        var existing = _store.GetById(employee.Id)
            ?? throw new RpcException(new Status(StatusCode.NotFound, "کارمند یافت نشد."));

        if (_store.NationalCodeExists(employee.NationalCode, employee.Id))
            throw new RpcException(new Status(StatusCode.AlreadyExists, "کد ملی تکراری است."));

        _store.Update(employee);
        _logger.LogInformation("Employee updated: Id={Id}", employee.Id);

        return Task.FromResult(new EmployeeResponse { Employee = _store.GetById(employee.Id) });
    }

    public override Task<DeleteEmployeeResponse> DeleteEmployee(DeleteEmployeeRequest request, ServerCallContext context)
    {
        var deleted = _store.Delete(request.Id);
        if (!deleted)
            throw new RpcException(new Status(StatusCode.NotFound, "کارمند یافت نشد."));

        _logger.LogInformation("Employee deleted: Id={Id}", request.Id);
        return Task.FromResult(new DeleteEmployeeResponse { Success = true });
    }

    private void ValidateEmployee(string name, string family, string nationalCode, string birthDate)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "نام الزامی است."));

        if (string.IsNullOrWhiteSpace(family))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "نام خانوادگی الزامی است."));

        ValidateNationalCode(nationalCode);
        ValidateBirthDate(birthDate);
    }

    private void ValidateNationalCode(string? nationalCode)
    {
        if (string.IsNullOrWhiteSpace(nationalCode))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "کد ملی الزامی است."));

        nationalCode = nationalCode.Trim();

        if (!nationalCode.All(char.IsDigit) || nationalCode.Length > 13)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "کد ملی باید فقط عددی و حداکثر ۱۳ رقم باشد."));

        if (nationalCode.Length == 10)
        {
            if (!IsValidIranianNationalCode(nationalCode))
                throw new RpcException(new Status(StatusCode.InvalidArgument, "کد ملی ایرانی معتبر نیست."));
        }
        else if (nationalCode.Length is 7 or 9 or 11 or 13)
        {
            // کد ملی اتباع با طول مجاز
        }
        else
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "طول کد ملی معتبر نیست. برای ایرانی ۱۰ رقم، برای اتباع ۷، ۹، ۱۱ یا ۱۳ رقم وارد کنید."));
        }
    }

    private static bool IsValidIranianNationalCode(string code)
    {
        if (code.Distinct().Count() == 1) return false;

        var digits = code.Select(c => c - '0').ToArray();
        var sum = 0;
        for (int i = 0; i < 9; i++)
            sum += digits[i] * (10 - i);

        var remainder = sum % 11;
        var checkDigit = digits[9];

        return remainder < 2
            ? checkDigit == remainder
            : checkDigit == 11 - remainder;
    }

    private void ValidateBirthDate(string? birthDate)
    {
        if (string.IsNullOrWhiteSpace(birthDate))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "تاریخ تولد الزامی است."));

        var parts = birthDate.Trim().Split('/');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var year)
            || !int.TryParse(parts[1], out var month)
            || !int.TryParse(parts[2], out var day))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "فرمت تاریخ تولد باید مثل 1370/05/12 باشد."));
        }

        var calendar = new PersianCalendar();
        int currentYear = calendar.GetYear(DateTime.Today);

        if (year < 1300 || year > currentYear || month < 1 || month > 12)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "تاریخ تولد معتبر نیست."));

        if (day < 1 || day > calendar.GetDaysInMonth(year, month))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "روز وارد شده برای این ماه معتبر نیست."));

        int ty = calendar.GetYear(DateTime.Today);
        int tm = calendar.GetMonth(DateTime.Today);
        int td = calendar.GetDayOfMonth(DateTime.Today);

        if (year > ty || (year == ty && month > tm) || (year == ty && month == tm && day > td))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "تاریخ تولد نمی‌تواند در آینده باشد."));
    }
}
