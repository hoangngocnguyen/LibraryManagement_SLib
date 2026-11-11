using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý thể loại (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
public class CategoryController(CategoryService _categoryService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var categories = await _categoryService.ListAsync();
        return View(categories);
    }

    /// <summary>
    /// Hiển thị form bổ sung thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Title = "Bổ sung thể loại";
        ViewBag.ParentCategories = await _categoryService.ListAsync();
        return View("Edit", new Category { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung thể loại.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category data)
    {
        // Gán trước ViewBag để nếu Filter render lại form khi lỗi thì dropdown cha vẫn đủ dữ liệu
        ViewBag.Title = "Bổ sung thể loại";
        ViewBag.ParentCategories = await _categoryService.ListAsync();

        await _categoryService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung thể loại thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryService.GetRequiredAsync(id);
        var allCategories = await _categoryService.ListAsync();

        ViewBag.Title = "Chỉnh sửa thể loại";
        ViewBag.ParentCategories = allCategories.Where(c => c.CategoryId != id).ToList();
        return View("Edit", category);
    }

    /// <summary>
    /// Cập nhật thông tin thể loại.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Category data)
    {
        var allCategories = await _categoryService.ListAsync();
        ViewBag.Title = "Chỉnh sửa thể loại";
        ViewBag.ParentCategories = allCategories.Where(c => c.CategoryId != data.CategoryId).ToList();

        await _categoryService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật thể loại thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categoryService.GetRequiredAsync(id);
        ViewBag.InUse = await _categoryService.InUseAsync(id);
        return View(category);
    }

    /// <summary>
    /// Xử lý xóa thể loại.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _categoryService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa thể loại thành công!";
        return RedirectToAction(nameof(Index));
    }
}
