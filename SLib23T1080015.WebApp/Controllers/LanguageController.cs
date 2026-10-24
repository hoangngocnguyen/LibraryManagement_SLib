using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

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
        return View(new Language { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung ngôn ngữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Language data)
    {
        ModelState.Clear();

        try
        {
            await _languageService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var language = await _languageService.GetAsync(id);
        if (language == null)
            return NotFound();

        return View(language);
    }

    /// <summary>
    /// Cập nhật thông tin ngôn ngữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Language data)
    {
        ModelState.Clear();

        try
        {
            await _languageService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa ngôn ngữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var language = await _languageService.GetAsync(id);
        if (language == null)
            return NotFound();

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
        try
        {
            await _languageService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var language = await _languageService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _languageService.InUseAsync(id);
            return View(language);
        }
    }
}
