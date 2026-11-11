using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý vị trí lưu trữ (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
public class LocationController(LocationService _locationService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var locations = await _locationService.ListAsync();
        return View(locations);
    }

    /// <summary>
    /// Hiển thị form bổ sung vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung vị trí lưu trữ";
        return View("Edit", new Location { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung vị trí lưu trữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Location data)
    {
        await _locationService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung vị trí lưu trữ thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var location = await _locationService.GetRequiredAsync(id);
        ViewBag.Title = "Chỉnh sửa vị trí lưu trữ";
        return View("Edit", location);
    }

    /// <summary>
    /// Cập nhật thông tin vị trí lưu trữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Location data)
    {
        await _locationService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật vị trí lưu trữ thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var location = await _locationService.GetRequiredAsync(id);
        ViewBag.InUse = await _locationService.InUseAsync(id);
        return View(location);
    }

    /// <summary>
    /// Xử lý xóa vị trí lưu trữ.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _locationService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa vị trí lưu trữ thành công!";
        return RedirectToAction(nameof(Index));
    }
}
