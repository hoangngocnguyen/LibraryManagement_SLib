using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface ISystemSettingRepository
{
    Task<IList<SystemSetting>> ListAsync();
    Task<SystemSetting?> GetAsync(string key);
    Task<bool> UpdateAsync(string key, string value, string updatedBy);
}
