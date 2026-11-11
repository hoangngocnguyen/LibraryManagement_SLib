using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý nhà xuất bản (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
public class PublisherController(PublisherService _publisherService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var publishers = await _publisherService.ListAsync();
        return View(publishers);
    }

    /// <summary>
    /// Hiển thị form bổ sung nhà xuất bản.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung nhà xuất bản";
        return View("Edit", new Publisher { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung nhà xuất bản.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Publisher data)
    {
        await _publisherService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung nhà xuất bản thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var publisher = await _publisherService.GetRequiredAsync(id);
        ViewBag.Title = "Chỉnh sửa nhà xuất bản";
        return View("Edit", publisher);
    }

    /// <summary>
    /// Cập nhật thông tin nhà xuất bản.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Publisher data)
    {
        await _publisherService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật nhà xuất bản thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var publisher = await _publisherService.GetRequiredAsync(id);
        ViewBag.InUse = await _publisherService.InUseAsync(id);
        return View(publisher);
    }

    /// <summary>
    /// Xử lý xóa nhà xuất bản.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _publisherService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa nhà xuất bản thành công!";
        return RedirectToAction(nameof(Index));
    }
}
