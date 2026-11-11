using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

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
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Bổ sung thể loại";
            ViewBag.ParentCategories = await _categoryService.ListAsync();
            return View("Edit", data);
        }

        try
        {
            await _categoryService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Bổ sung thể loại";
            ViewBag.ParentCategories = await _categoryService.ListAsync();
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryService.GetAsync(id);
        if (category == null)
            return RedirectToAction(nameof(Index));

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
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Chỉnh sửa thể loại";
            var allCategories = await _categoryService.ListAsync();
            ViewBag.ParentCategories = allCategories.Where(c => c.CategoryId != data.CategoryId).ToList();
            return View("Edit", data);
        }

        try
        {
            await _categoryService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Chỉnh sửa thể loại";
            var allCategories = await _categoryService.ListAsync();
            ViewBag.ParentCategories = allCategories.Where(c => c.CategoryId != data.CategoryId).ToList();
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa thể loại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categoryService.GetAsync(id);
        if (category == null)
            return NotFound();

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
        try
        {
            await _categoryService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var category = await _categoryService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _categoryService.InUseAsync(id);
            return View(category);
        }
    }
}
