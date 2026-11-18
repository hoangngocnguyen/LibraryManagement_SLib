using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý thể loại và hiển thị lỗi nghiệp vụ trên form hoặc danh sách.
/// </summary>
public class CategoryController(CategoryService _categoryService) : Controller
{
    private async Task LoadParentsAsync(int? excludeId = null)
    {
        var categories = await _categoryService.ListAsync();
        ViewBag.ParentCategories = categories.Where(c => c.CategoryId != excludeId).ToList();
    }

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
        await LoadParentsAsync();
        return View("Edit", new Category { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung thể loại.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category data)
    {
        ViewBag.Title = "Bổ sung thể loại";
        await LoadParentsAsync();
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _categoryService.AddAsync(data);
            TempData["SuccessMessage"] = "Bổ sung thể loại thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var category = await _categoryService.GetRequiredAsync(id);
            await LoadParentsAsync(id);
            ViewBag.Title = "Chỉnh sửa thể loại";
            return View("Edit", category);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Cập nhật thông tin thể loại.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Category data)
    {
        ViewBag.Title = "Chỉnh sửa thể loại";
        await LoadParentsAsync(data.CategoryId);
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _categoryService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật thông tin thể loại thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var category = await _categoryService.GetRequiredAsync(id);
            ViewBag.InUse = await _categoryService.InUseAsync(id);
            return View(category);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Xử lý xóa thể loại.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _categoryService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa thể loại thành công!";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
