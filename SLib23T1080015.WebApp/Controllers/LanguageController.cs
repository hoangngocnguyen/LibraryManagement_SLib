using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý ngôn ngữ (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
public class LanguageController(LanguageService _languageService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var languages = await _languageService.ListAsync();
        return View(languages);
    }

    /// <summary>
    /// Hiển thị form bổ sung ngôn ngữ.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung ngôn ngữ";
        return View("Edit", new Language { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung ngôn ngữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Language data)
    {
        await _languageService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung ngôn ngữ thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var language = await _languageService.GetRequiredAsync(id);
        ViewBag.Title = "Chỉnh sửa ngôn ngữ";
        return View("Edit", language);
    }

    /// <summary>
    /// Cập nhật thông tin ngôn ngữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Language data)
    {
        await _languageService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật ngôn ngữ thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var language = await _languageService.GetRequiredAsync(id);
        ViewBag.InUse = await _languageService.InUseAsync(id);
        return View(language);
    }

    /// <summary>
    /// Xử lý xóa ngôn ngữ.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _languageService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa ngôn ngữ thành công!";
        return RedirectToAction(nameof(Index));
    }
}
