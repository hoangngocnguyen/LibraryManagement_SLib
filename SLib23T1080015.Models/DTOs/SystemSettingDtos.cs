using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.Models.DTOs;

public class UpdateSystemSettingDto
{
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
}

public class SystemSettingsPageViewModel
{
    public List<SystemSetting> Settings { get; set; } = new();
}
