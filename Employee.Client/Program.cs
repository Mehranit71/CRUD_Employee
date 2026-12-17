using Employee.Grpc.Protos;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = System.Text.Encoding.UTF8;


var channel = GrpcChannel.ForAddress("https://localhost:7009");
var client = new EmployeeService.EmployeeServiceClient(channel);

try
{
    // CREATE
    var created = await client.CreateEmployeeAsync(new CreateEmployeeRequest
    {
        Name = "Mehran",
        Family = "Mohammadi",
        NationalCode = "0010020030",
        BirthDate = "1370/05/12"
    });
    Console.WriteLine($"[Create] Id={created.Employee.Id}, Name={created.Employee.Name} {created.Employee.Family}");

    var id = created.Employee.Id;

    // GET
    var fetched = await client.GetEmployeeAsync(new GetEmployeeRequest { Id = id });
    Console.WriteLine($"[Get] Id={fetched.Employee.Id}, NationalCode={fetched.Employee.NationalCode}");

    // UPDATE
    var updated = await client.UpdateEmployeeAsync(new UpdateEmployeeRequest
    {
        Employee = new Employee.Grpc.Protos.Employee
        {
            Id = id,
            Name = "Mehran Updated",
            Family = fetched.Employee.Family,
            NationalCode = fetched.Employee.NationalCode,
            BirthDate = fetched.Employee.BirthDate
        }
    });
    Console.WriteLine($"[Update] Name={updated.Employee.Name}");

    // GET ALL
    var all = await client.GetAllEmployeesAsync(new GetAllEmployeesRequest());
    Console.WriteLine($"[GetAll] Count={all.Employees.Count}");

    // DELETE
    var deleted = await client.DeleteEmployeeAsync(new DeleteEmployeeRequest { Id = id });
    Console.WriteLine($"[Delete] Success={deleted.Success}");

    // تست خطا: کارمند وجود ندارد
    await client.GetEmployeeAsync(new GetEmployeeRequest { Id = 99999 });
}
catch (RpcException ex)
{
    Console.WriteLine($"[Error] {ex.Status.StatusCode} - {ex.Status.Detail}");
}

Console.WriteLine("Done.");
