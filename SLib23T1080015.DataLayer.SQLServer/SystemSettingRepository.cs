using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class SystemSettingRepository(DbHelper dbHelper) : ISystemSettingRepository
{
    public async Task<IList<SystemSetting>> ListAsync()
    {
        using var db = dbHelper.GetConnection();
        var rows = await db.QueryAsync<SystemSetting>("SELECT [Key],[Value],DataType,Category,DisplayName,Description,UpdatedBy,UpdatedAt FROM dbo.SystemSettings ORDER BY Category,DisplayName");
        return rows.ToList();
    }

    public async Task<SystemSetting?> GetAsync(string key)
    {
        using var db = dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<SystemSetting>("SELECT [Key],[Value],DataType,Category,DisplayName,Description,UpdatedBy,UpdatedAt FROM dbo.SystemSettings WHERE [Key]=@key", new { key });
    }

    public async Task<bool> UpdateAsync(string key, string value, string updatedBy)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteAsync("UPDATE dbo.SystemSettings SET [Value]=@value,UpdatedBy=@updatedBy,UpdatedAt=SYSDATETIME() WHERE [Key]=@key", new { key, value, updatedBy }) == 1;
    }
}
