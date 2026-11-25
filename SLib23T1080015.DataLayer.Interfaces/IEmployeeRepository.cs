using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IEmployeeRepository
{
    Task<IList<EmployeeListDto>> ListAsync(string? searchKeyword);
    Task<Employee?> GetByIdAsync(int employeeId);
    Task<Employee?> GetByEmailAsync(string email);
    Task<int> AddAsync(Employee employee, IEnumerable<int> roleIds);
    Task<bool> UpdateAsync(Employee employee, IEnumerable<int> roleIds);
    Task<bool> UpdatePasswordAsync(int employeeId, string passwordHash);
    Task<bool> UpdateStatusAsync(int employeeId, bool isWorking);
    Task<bool> IsEmailDuplicatedAsync(string email, int excludeEmployeeId);

    // Phân quyền N-N
    Task<IList<string>> GetRolesByEmployeeIdAsync(int employeeId);
    Task<IList<int>> GetRoleIdsByEmployeeIdAsync(int employeeId);
    Task<IList<Role>> GetAllRolesAsync();
}
