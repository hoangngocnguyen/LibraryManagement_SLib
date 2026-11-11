using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý tác giả (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
public class AuthorController(AuthorService _authorService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var authors = await _authorService.ListAsync();
        return View(authors);
    }

    /// <summary>
    /// Hiển thị form bổ sung tác giả.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung tác giả";
        return View("Edit", new Author { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung tác giả.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Author data)
    {
        await _authorService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung tác giả thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var author = await _authorService.GetRequiredAsync(id);
        ViewBag.Title = "Chỉnh sửa tác giả";
        return View("Edit", author);
    }

    /// <summary>
    /// Cập nhật thông tin tác giả.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Author data)
    {
        await _authorService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật thông tin tác giả thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await _authorService.GetRequiredAsync(id);
        ViewBag.InUse = await _authorService.InUseAsync(id);
        return View(author);
    }

    /// <summary>
    /// Xử lý xóa tác giả.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _authorService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa tác giả thành công!";
        return RedirectToAction(nameof(Index));
    }
}
