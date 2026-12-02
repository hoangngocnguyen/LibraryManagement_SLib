using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý tác giả và hiển thị lỗi nghiệp vụ trên form hoặc danh sách.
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
        ViewBag.Title = "Bổ sung tác giả";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _authorService.AddAsync(data);
            TempData["SuccessMessage"] = "Bổ sung tác giả thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Tạo nhanh tác giả từ màn hình cập nhật đầu sách (AJAX JSON).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate([FromBody] QuickCreateAuthorRequest request)
    {
        var name = request?.AuthorName?.Trim() ?? string.Empty;
        try
        {
            var newId = await _authorService.AddAsync(new Author
            {
                AuthorName = name,
                IsActive = true
            });
            return Ok(new { id = newId, name });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    public sealed class QuickCreateAuthorRequest
    {
        public string? AuthorName { get; set; }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var author = await _authorService.GetRequiredAsync(id);
            ViewBag.Title = "Chỉnh sửa tác giả";
            return View("Edit", author);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Cập nhật thông tin tác giả.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Author data)
    {
        ViewBag.Title = "Chỉnh sửa tác giả";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _authorService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật thông tin tác giả thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }

    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var author = await _authorService.GetRequiredAsync(id);
            ViewBag.InUse = await _authorService.InUseAsync(id);
            return View(author);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Xử lý xóa tác giả.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _authorService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Xóa tác giả thành công!";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
