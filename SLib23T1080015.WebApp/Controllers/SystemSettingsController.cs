using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.WebApp.Controllers;

[Authorize(Roles = WebUserRoles.Administrator)]
public class SystemSettingsController(SystemSettingService settings) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
        => View(new SystemSettingsPageViewModel { Settings = (await settings.ListAsync()).ToList() });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(UpdateSystemSettingDto data)
    {
        try
        {
            var updatedBy = User.Identity?.Name ?? "Admin";
            await settings.UpdateAsync(data, updatedBy);
            TempData["SuccessMessage"] = "Đã cập nhật cấu hình.";
        }
        catch (BusinessException ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
