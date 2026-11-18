using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý nhà xuất bản và hiển thị lỗi nghiệp vụ trên form hoặc danh sách.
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
        ViewBag.Title = "Bổ sung nhà xuất bản";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _publisherService.AddAsync(data);
            TempData["SuccessMessage"] = "Bổ sung nhà xuất bản thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var publisher = await _publisherService.GetRequiredAsync(id);
            ViewBag.Title = "Chỉnh sửa nhà xuất bản";
            return View("Edit", publisher);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Cập nhật thông tin nhà xuất bản.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Publisher data)
    {
        ViewBag.Title = "Chỉnh sửa nhà xuất bản";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _publisherService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật thông tin nhà xuất bản thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var publisher = await _publisherService.GetRequiredAsync(id);
            ViewBag.InUse = await _publisherService.InUseAsync(id);
            return View(publisher);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Xử lý xóa nhà xuất bản.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _publisherService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa nhà xuất bản thành công!";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
