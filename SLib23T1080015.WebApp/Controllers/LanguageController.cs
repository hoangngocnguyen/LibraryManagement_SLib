using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý ngôn ngữ và hiển thị lỗi nghiệp vụ trên form hoặc danh sách.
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
        ViewBag.Title = "Bổ sung ngôn ngữ";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _languageService.AddAsync(data);
            TempData["SuccessMessage"] = "Bổ sung ngôn ngữ thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var language = await _languageService.GetRequiredAsync(id);
            ViewBag.Title = "Chỉnh sửa ngôn ngữ";
            return View("Edit", language);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Cập nhật thông tin ngôn ngữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Language data)
    {
        ViewBag.Title = "Chỉnh sửa ngôn ngữ";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _languageService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật thông tin ngôn ngữ thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var language = await _languageService.GetRequiredAsync(id);
            ViewBag.InUse = await _languageService.InUseAsync(id);
            return View(language);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Xử lý xóa ngôn ngữ.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _languageService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa ngôn ngữ thành công!";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
