using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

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
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Bổ sung tác giả";
            return View("Edit", data);
        }

        try
        {
            await _authorService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var author = await _authorService.GetAsync(id);
        if (author == null)
            return RedirectToAction(nameof(Index));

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
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Chỉnh sửa tác giả";
            return View("Edit", data);
        }

        try
        {
            await _authorService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa tác giả.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await _authorService.GetAsync(id);
        if (author == null)
            return NotFound();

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
        try
        {
            await _authorService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var author = await _authorService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _authorService.InUseAsync(id);
            return View(author);
        }
    }
}
