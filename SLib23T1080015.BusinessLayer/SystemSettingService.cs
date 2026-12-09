using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class SystemSettingService(ISystemSettingRepository repository, IMemoryCache cache)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private static readonly Dictionary<string, (string Type, string Category, string Name, string Description, string Default)> Catalog = new()
    {
        ["Acquisition.MaxQuantityPerItem"] = ("Integer", "Nhập kho", "Số bản tối đa mỗi đầu sách", "Giới hạn số bản nhập của một đầu sách trên một phiếu.", "2000"),
        ["Acquisition.MaxItemsPerBatch"] = ("Integer", "Nhập kho", "Số đầu sách tối đa mỗi phiếu", "Giới hạn số đầu sách khác nhau trên một phiếu nhập.", "100"),
        ["Loan.BlockBorrowWhenOverdue"] = ("Boolean", "Lưu thông", "Chặn mượn khi có sách quá hạn", "Không cho lập phiếu mượn mới khi bạn đọc còn sách quá hạn.", "true"),
        ["Member.DefaultCardValidityMonths"] = ("Integer", "Thẻ bạn đọc", "Thời hạn thẻ mặc định (tháng)", "Thời hạn áp dụng khi cấp thẻ mà không nhập ngày hết hạn.", "12"),
        ["System.LibraryName"] = ("String", "Hệ thống", "Tên thư viện", "Tên hiển thị trên phiếu mượn và thẻ bạn đọc.", "THƯ VIỆN SLIB")
    };

    public async Task<IList<SystemSetting>> ListAsync() => await repository.ListAsync();

    public async Task<int> GetIntAsync(string key, int fallback)
    {
        var value = await GetValueAsync(key);
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < 1 || parsed > 100000)
            return fallback;
        return key == "Member.DefaultCardValidityMonths" && parsed > 48 ? fallback : parsed;
    }

    public async Task<bool> GetBoolAsync(string key, bool fallback)
    {
        var value = await GetValueAsync(key);
        return bool.TryParse(value, out var parsed) ? parsed : fallback;
    }

    public async Task<string> GetStringAsync(string key, string fallback)
    {
        var value = await GetValueAsync(key);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    public async Task UpdateAsync(UpdateSystemSettingDto dto, string updatedBy)
    {
        if (dto is null || !Catalog.TryGetValue(dto.Key, out var definition))
            throw new BusinessException("Cấu hình không hợp lệ.");
        var value = dto.Value?.Trim() ?? string.Empty;
        if (definition.Type == "Integer")
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) || number < 1 || number > 100000)
                throw new BusinessException("Giá trị phải là số nguyên từ 1 đến 100.000.", nameof(dto.Value));
            if (dto.Key == "Member.DefaultCardValidityMonths" && number > 48)
                throw new BusinessException("Thời hạn thẻ mặc định không được vượt quá 48 tháng.", nameof(dto.Value));
        }
        else if (definition.Type == "Boolean" && !bool.TryParse(value, out _))
            throw new BusinessException("Giá trị bật/tắt không hợp lệ.", nameof(dto.Value));
        else if (definition.Type == "String" && (string.IsNullOrWhiteSpace(value) || value.Length > 200))
            throw new BusinessException("Tên thư viện không được để trống và tối đa 200 ký tự.", nameof(dto.Value));

        if (!await repository.UpdateAsync(dto.Key, value, updatedBy))
            throw new BusinessException("Không tìm thấy cấu hình cần cập nhật.");
        cache.Remove(CacheKey(dto.Key));
    }

    private async Task<string?> GetValueAsync(string key)
    {
        if (!Catalog.ContainsKey(key)) return null;
        return await cache.GetOrCreateAsync(CacheKey(key), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            try { return (await repository.GetAsync(key))?.Value; }
            catch { return null; }
        });
    }

    private static string CacheKey(string key) => $"SystemSetting:{key}";
}
