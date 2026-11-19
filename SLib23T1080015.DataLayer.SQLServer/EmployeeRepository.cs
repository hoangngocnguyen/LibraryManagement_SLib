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
        const string sql = @"SELECT e.EmployeeId, e.FirstName, e.LastName, e.Email, e.Phone, e.IsWorking,
                                    COUNT(l.LoanId) AS CreatedLoansCount
                             FROM dbo.Employees e
                             LEFT JOIN dbo.Loans l ON l.EmployeeId = e.EmployeeId
                             WHERE @Keyword IS NULL OR e.FirstName LIKE @Pattern OR e.LastName LIKE @Pattern
                                   OR e.Email LIKE @Pattern OR e.Phone LIKE @Pattern
                             GROUP BY e.EmployeeId, e.FirstName, e.LastName, e.Email, e.Phone, e.IsWorking
                             ORDER BY e.LastName, e.FirstName";
        var keyword = string.IsNullOrWhiteSpace(searchKeyword) ? null : searchKeyword.Trim();
        var rows = await connection.QueryAsync<EmployeeListDto>(sql, new { Keyword = keyword, Pattern = keyword is null ? null : $"%{keyword}%" });
        return rows.ToList();
    }
    public async Task<Employee?> GetByIdAsync(int employeeId)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<Employee>("SELECT * FROM dbo.Employees WHERE EmployeeId = @employeeId", new { employeeId });
    }
    public async Task<Employee?> GetByEmailAsync(string email)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.QueryFirstOrDefaultAsync<Employee>("SELECT * FROM dbo.Employees WHERE Email = @email", new { email });
    }
    public async Task<int> AddAsync(Employee employee)
    {
        using var connection = dbHelper.GetConnection();
        const string sql = @"INSERT INTO dbo.Employees(FirstName, LastName, DateOfBirth, Email, Phone, Address, Password, IsWorking)
                             VALUES (@FirstName, @LastName, @DateOfBirth, @Email, @Phone, @Address, @Password, @IsWorking);
                             SELECT CAST(SCOPE_IDENTITY() AS INT);";
        return await connection.ExecuteScalarAsync<int>(sql, employee);
    }
    public async Task<bool> UpdateAsync(Employee employee)
    {
        using var connection = dbHelper.GetConnection();
        const string sql = @"UPDATE dbo.Employees SET FirstName=@FirstName, LastName=@LastName, DateOfBirth=@DateOfBirth,
                             Email=@Email, Phone=@Phone, Address=@Address, IsWorking=@IsWorking WHERE EmployeeId=@EmployeeId";
        return await connection.ExecuteAsync(sql, employee) > 0;
    }
    public async Task<bool> UpdatePasswordAsync(int employeeId, string password)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteAsync("UPDATE dbo.Employees SET Password=@password WHERE EmployeeId=@employeeId AND IsWorking=1", new { employeeId, password }) > 0;
    }
    public async Task<bool> UpdateStatusAsync(int employeeId, bool isWorking)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteAsync("UPDATE dbo.Employees SET IsWorking=@isWorking WHERE EmployeeId=@employeeId", new { employeeId, isWorking }) > 0;
    }
    public async Task<bool> IsEmailDuplicatedAsync(string email, int excludeEmployeeId)
    {
        using var connection = dbHelper.GetConnection();
        return await connection.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Employees WHERE Email=@email AND EmployeeId<>@excludeEmployeeId) THEN 1 ELSE 0 END", new { email, excludeEmployeeId });
    }
}
