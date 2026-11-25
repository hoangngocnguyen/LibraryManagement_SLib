using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class EmployeeService(IEmployeeRepository repository)
{
    public Task<IList<EmployeeListDto>> ListAsync(string? keyword) => repository.ListAsync(keyword);

    public async Task<Employee?> AuthenticateAsync(string email, string password)
    {
        var employee = await repository.GetByEmailAsync(email.Trim());
        if (employee is null || string.IsNullOrEmpty(employee.Password) || !string.Equals(password, employee.Password, StringComparison.Ordinal))
            throw new BusinessException("Email hoặc mật khẩu không chính xác.");
        if (!employee.IsWorking)
            throw new BusinessException("Tài khoản này đã bị khóa hoặc nhân viên đã thôi việc.");
        return employee;
    }

    public async Task<Employee> GetRequiredAsync(int id)
    {
        if (id <= 0) throw new BusinessException("Không tìm thấy nhân viên.");
        return await repository.GetByIdAsync(id) ?? throw new BusinessException("Không tìm thấy nhân viên.");
    }

    /// <summary>
    /// Lấy danh sách tên role của nhân viên. Nếu chưa gán, mặc định là EMPLOYEE.
    /// </summary>
    public async Task<IList<string>> GetRolesAsync(int employeeId)
    {
        var roles = await repository.GetRolesByEmployeeIdAsync(employeeId);
        if (roles == null || roles.Count == 0)
            return new List<string> { "EMPLOYEE" }; // default role
        return roles;
    }

    public async Task<IList<Role>> GetAllRolesAsync() => await repository.GetAllRolesAsync();

    public async Task<IList<int>> GetRoleIdsByEmployeeIdAsync(int employeeId)
        => await repository.GetRoleIdsByEmployeeIdAsync(employeeId);

    public async Task<int> CreateEmployeeAsync(EmployeeEditDto dto)
    {
        Validate(dto, isCreate: true);
        var email = dto.Email.Trim();
        if (await repository.IsEmailDuplicatedAsync(email, 0))
            throw new BusinessException("Email đã được sử dụng.", nameof(dto.Email));
        var employee = Map(dto);
        employee.Email = email;
        employee.Password = dto.Password;
        employee.IsWorking = true;

        // Nếu không chọn role, gán mặc định EMPLOYEE
        var roleIds = dto.SelectedRoleIds.Count > 0
            ? dto.SelectedRoleIds
            : await GetDefaultRoleIds();

        return await repository.AddAsync(employee, roleIds);
    }

    public async Task UpdateEmployeeAsync(EmployeeEditDto dto)
    {
        Validate(dto, isCreate: false);
        var existing = await GetRequiredAsync(dto.EmployeeId);
        var email = dto.Email.Trim();
        if (await repository.IsEmailDuplicatedAsync(email, dto.EmployeeId))
            throw new BusinessException("Email đã được sử dụng.", nameof(dto.Email));
        var employee = Map(dto);
        employee.Email = email;
        employee.Password = string.IsNullOrWhiteSpace(dto.Password) ? existing.Password : dto.Password;

        // Nếu không chọn role, giữ role hiện tại
        var roleIds = dto.SelectedRoleIds.Count > 0
            ? dto.SelectedRoleIds
            : (await repository.GetRoleIdsByEmployeeIdAsync(dto.EmployeeId)).ToList();

        if (!await repository.UpdateAsync(employee, roleIds))
            throw new BusinessException("Không thể cập nhật nhân viên.");
    }

    public async Task UpdateStatusAsync(int id, bool isWorking)
    {
        var employee = await GetRequiredAsync(id);
        if (!isWorking && employee.IsWorking && !await repository.UpdateStatusAsync(id, false))
            throw new BusinessException("Không thể cập nhật trạng thái nhân viên.");
        if (isWorking && !employee.IsWorking && !await repository.UpdateStatusAsync(id, true))
            throw new BusinessException("Không thể cập nhật trạng thái nhân viên.");
    }

    public async Task ChangePasswordAsync(int employeeId, string oldPassword, string newPassword, string confirmPassword)
    {
        var employee = await GetRequiredAsync(employeeId);
        if (!employee.IsWorking || string.IsNullOrEmpty(employee.Password) || !string.Equals(oldPassword, employee.Password, StringComparison.Ordinal))
            throw new BusinessException("Mật khẩu hiện tại không chính xác.", nameof(ChangePasswordDto.CurrentPassword));
        if (newPassword.Length < 6) throw new BusinessException("Mật khẩu mới tối thiểu 6 ký tự.", nameof(ChangePasswordDto.NewPassword));
        if (newPassword.Length > 50) throw new BusinessException("Mật khẩu tối đa 50 ký tự.", nameof(ChangePasswordDto.NewPassword));
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            throw new BusinessException("Xác nhận mật khẩu mới không khớp.", nameof(ChangePasswordDto.ConfirmPassword));
        if (!await repository.UpdatePasswordAsync(employeeId, newPassword))
            throw new BusinessException("Không thể đổi mật khẩu cho tài khoản này.");
    }

    // Lấy RoleId của role EMPLOYEE để gán mặc định
    private async Task<List<int>> GetDefaultRoleIds()
    {
        var allRoles = await repository.GetAllRolesAsync();
        var emp = allRoles.FirstOrDefault(r => r.Name == "EMPLOYEE");
        return emp != null ? new List<int> { emp.RoleId } : new List<int>();
    }

    private static void Validate(EmployeeEditDto dto, bool isCreate)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (string.IsNullOrWhiteSpace(dto.FirstName)) throw new BusinessException("Vui lòng nhập tên.", nameof(dto.FirstName));
        if (dto.FirstName.Trim().Length > 100) throw new BusinessException("Tên tối đa 100 ký tự.", nameof(dto.FirstName));
        if (string.IsNullOrWhiteSpace(dto.LastName)) throw new BusinessException("Vui lòng nhập họ và tên đệm.", nameof(dto.LastName));
        if (dto.LastName.Trim().Length > 100) throw new BusinessException("Họ và tên đệm tối đa 100 ký tự.", nameof(dto.LastName));
        if (string.IsNullOrWhiteSpace(dto.Email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(dto.Email.Trim()))
            throw new BusinessException("Email không đúng định dạng.", nameof(dto.Email));
        if (dto.Email.Trim().Length > 255) throw new BusinessException("Email tối đa 255 ký tự.", nameof(dto.Email));
        if (dto.DateOfBirth > DateTime.Today) throw new BusinessException("Ngày sinh không được là ngày trong tương lai.", nameof(dto.DateOfBirth));
        if (isCreate && string.IsNullOrWhiteSpace(dto.Password)) throw new BusinessException("Vui lòng nhập mật khẩu.", nameof(dto.Password));
        if (!string.IsNullOrEmpty(dto.Password) && dto.Password.Length < 6) throw new BusinessException("Mật khẩu tối thiểu 6 ký tự.", nameof(dto.Password));
        if (!string.IsNullOrEmpty(dto.Password) && dto.Password.Length > 50) throw new BusinessException("Mật khẩu tối đa 50 ký tự.", nameof(dto.Password));
        if (isCreate && string.IsNullOrWhiteSpace(dto.ConfirmPassword)) throw new BusinessException("Vui lòng nhập lại mật khẩu.", nameof(dto.ConfirmPassword));
        if (!string.IsNullOrEmpty(dto.Password) && !string.Equals(dto.Password, dto.ConfirmPassword, StringComparison.Ordinal))
            throw new BusinessException("Xác nhận mật khẩu không khớp.", nameof(dto.ConfirmPassword));
        if (string.IsNullOrEmpty(dto.Password) && !string.IsNullOrEmpty(dto.ConfirmPassword))
            throw new BusinessException("Chỉ nhập lại mật khẩu khi đặt mật khẩu mới.", nameof(dto.ConfirmPassword));
    }

    private static Employee Map(EmployeeEditDto dto) => new()
    {
        EmployeeId = dto.EmployeeId,
        FirstName = dto.FirstName.Trim(), LastName = dto.LastName.Trim(), DateOfBirth = dto.DateOfBirth,
        Email = dto.Email.Trim(), Phone = dto.Phone?.Trim(), Address = dto.Address?.Trim(), IsWorking = dto.IsWorking
    };
}
