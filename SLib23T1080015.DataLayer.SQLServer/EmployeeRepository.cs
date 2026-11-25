using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class EmployeeRepository(DbHelper dbHelper) : IEmployeeRepository
{
    public async Task<IList<EmployeeListDto>> ListAsync(string? searchKeyword)
    {
        using var connection = dbHelper.GetConnection();
        // Tách subquery roles riêng để tránh Cartesian product với bảng Loans
        const string sql = @"
            SELECT e.EmployeeId, e.FirstName, e.LastName, e.Email, e.Phone, e.IsWorking,
                   (SELECT COUNT(*) FROM dbo.Loans l WHERE l.EmployeeId = e.EmployeeId) AS CreatedLoansCount,
                   (SELECT STRING_AGG(r.Name, ', ')
                    FROM dbo.EmployeeRoles er
                    JOIN dbo.Roles r ON r.RoleID = er.RoleId
                    WHERE er.EmployeeId = e.EmployeeId) AS RolesSummary
            FROM dbo.Employees e
            WHERE @Keyword IS NULL
               OR e.FirstName LIKE @Pattern OR e.LastName LIKE @Pattern
               OR e.Email LIKE @Pattern OR e.Phone LIKE @Pattern
            ORDER BY e.LastName, e.FirstName";

        var keyword = string.IsNullOrWhiteSpace(searchKeyword) ? null : searchKeyword.Trim();
        var rows = await connection.QueryAsync<EmployeeListDto>(sql, new { Keyword = keyword, Pattern = keyword is null ? null : $"%{keyword}%" });
        return rows.ToList();
    }

    public async Task<Employee?> GetByIdAsync(int employeeId)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<Employee>(
            "SELECT * FROM dbo.Employees WHERE EmployeeId = @employeeId", new { employeeId });
    }

    public async Task<Employee?> GetByEmailAsync(string email)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<Employee>(
            "SELECT * FROM dbo.Employees WHERE Email = @email", new { email });
    }

    public async Task<int> AddAsync(Employee employee, IEnumerable<int> roleIds)
    {
        using var connection = dbHelper.GetConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            const string insertSql = @"
                INSERT INTO dbo.Employees(FirstName, LastName, DateOfBirth, Email, Phone, Address, Password, IsWorking)
                VALUES (@FirstName, @LastName, @DateOfBirth, @Email, @Phone, @Address, @Password, @IsWorking);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            var newId = await connection.ExecuteScalarAsync<int>(insertSql, employee, transaction);

            foreach (var roleId in roleIds)
            {
                await connection.ExecuteAsync(
                    "INSERT INTO dbo.EmployeeRoles(EmployeeId, RoleId, AssignedAt) VALUES (@newId, @roleId, GETDATE())",
                    new { newId, roleId }, transaction);
            }

            transaction.Commit();
            return newId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(Employee employee, IEnumerable<int> roleIds)
    {
        using var connection = dbHelper.GetConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            const string updateSql = @"
                UPDATE dbo.Employees
                SET FirstName=@FirstName, LastName=@LastName, DateOfBirth=@DateOfBirth,
                    Email=@Email, Phone=@Phone, Address=@Address, IsWorking=@IsWorking
                WHERE EmployeeId=@EmployeeId";
            var rows = await connection.ExecuteAsync(updateSql, employee, transaction);

            // Xóa role cũ, insert role mới (replace pattern)
            await connection.ExecuteAsync(
                "DELETE FROM dbo.EmployeeRoles WHERE EmployeeId = @EmployeeId",
                new { employee.EmployeeId }, transaction);

            foreach (var roleId in roleIds)
            {
                await connection.ExecuteAsync(
                    "INSERT INTO dbo.EmployeeRoles(EmployeeId, RoleId, AssignedAt) VALUES (@EmployeeId, @roleId, GETDATE())",
                    new { employee.EmployeeId, roleId }, transaction);
            }

            transaction.Commit();
            return rows > 0;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdatePasswordAsync(int employeeId, string password)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteAsync(
            "UPDATE dbo.Employees SET Password=@password WHERE EmployeeId=@employeeId AND IsWorking=1",
            new { employeeId, password }) > 0;
    }

    public async Task<bool> UpdateStatusAsync(int employeeId, bool isWorking)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteAsync(
            "UPDATE dbo.Employees SET IsWorking=@isWorking WHERE EmployeeId=@employeeId",
            new { employeeId, isWorking }) > 0;
    }

    public async Task<bool> IsEmailDuplicatedAsync(string email, int excludeEmployeeId)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Employees WHERE Email=@email AND EmployeeId<>@excludeEmployeeId) THEN 1 ELSE 0 END",
            new { email, excludeEmployeeId });
    }

    public async Task<IList<string>> GetRolesByEmployeeIdAsync(int employeeId)
    {
        using var connection = dbHelper.GetConnection();
        const string sql = @"
            SELECT r.Name
            FROM dbo.Roles r
            JOIN dbo.EmployeeRoles er ON r.RoleID = er.RoleId
            WHERE er.EmployeeId = @employeeId";
        var roles = await connection.QueryAsync<string>(sql, new { employeeId });
        return roles.ToList();
    }

    public async Task<IList<int>> GetRoleIdsByEmployeeIdAsync(int employeeId)
    {
        using var connection = dbHelper.GetConnection();
        var ids = await connection.QueryAsync<int>(
            "SELECT RoleId FROM dbo.EmployeeRoles WHERE EmployeeId = @employeeId", new { employeeId });
        return ids.ToList();
    }

    public async Task<IList<Role>> GetAllRolesAsync()
    {
        using var connection = dbHelper.GetConnection();
        var roles = await connection.QueryAsync<Role>(
            "SELECT RoleID AS RoleId, Name, Description FROM dbo.Roles ORDER BY Name");
        return roles.ToList();
    }
}
