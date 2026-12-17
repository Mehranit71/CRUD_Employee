using Employee.Grpc.Protos;
using Grpc.Core;
using Microsoft.Extensions.Logging;

namespace Employee.Server.Services;

public class EmployeeGrpcService : Employee.Grpc.Protos.EmployeeService.EmployeeServiceBase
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
        Validate(request.Name, request.Family, request.NationalCode, request.BirthDate);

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

        Validate(employee.Name, employee.Family, employee.NationalCode, employee.BirthDate);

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

    private static void Validate(string name, string family, string nationalCode, string birthDate)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "نام الزامی است."));

        if (string.IsNullOrWhiteSpace(family))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "نام خانوادگی الزامی است."));

        if (string.IsNullOrWhiteSpace(nationalCode) || nationalCode.Length != 10 || !nationalCode.All(char.IsDigit))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "کد ملی باید ۱۰ رقم عددی باشد."));

        if (string.IsNullOrWhiteSpace(birthDate))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "تاریخ تولد الزامی است."));
    }
}
