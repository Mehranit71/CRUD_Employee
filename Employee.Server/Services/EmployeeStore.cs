using Employee.Grpc.Protos;

namespace Employee.Server.Services;

public class EmployeeStore
{
    private readonly List<Employee.Grpc.Protos.Employee> _employees = new();
    private long _nextId = 1;
    private readonly object _lock = new();

    public Employee.Grpc.Protos.Employee Add(Employee.Grpc.Protos.Employee employee)
    {
        lock (_lock)
        {
            employee.Id = _nextId++;
            _employees.Add(employee);
            return employee;
        }
    }

    public Employee.Grpc.Protos.Employee? GetById(long id)
    {
        lock (_lock)
        {
            return _employees.FirstOrDefault(e => e.Id == id);
        }
    }

    public List<Employee.Grpc.Protos.Employee> GetAll()
    {
        lock (_lock)
        {
            return _employees.ToList();
        }
    }

    public bool NationalCodeExists(string nationalCode, long excludeId = 0)
    {
        lock (_lock)
        {
            return _employees.Any(e => e.NationalCode == nationalCode && e.Id != excludeId);
        }
    }

    public bool Update(Employee.Grpc.Protos.Employee updated)
    {
        lock (_lock)
        {
            var existing = _employees.FirstOrDefault(e => e.Id == updated.Id);
            if (existing == null) return false;

            existing.Name = updated.Name;
            existing.Family = updated.Family;
            existing.NationalCode = updated.NationalCode;
            existing.BirthDate = updated.BirthDate;
            return true;
        }
    }

    public bool Delete(long id)
    {
        lock (_lock)
        {
            var existing = _employees.FirstOrDefault(e => e.Id == id);
            if (existing == null) return false;
            _employees.Remove(existing);
            return true;
        }
    }
}
