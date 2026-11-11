using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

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
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Bổ sung nhà xuất bản";
            return View("Edit", data);
        }

        try
        {
            await _publisherService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Bổ sung nhà xuất bản";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var publisher = await _publisherService.GetAsync(id);
        if (publisher == null)
            return RedirectToAction(nameof(Index));

        ViewBag.Title = "Chỉnh sửa nhà xuất bản";
        return View("Edit", publisher);
    }

    /// <summary>
    /// Cập nhật thông tin nhà xuất bản.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Publisher data)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Chỉnh sửa nhà xuất bản";
            return View("Edit", data);
        }

        try
        {
            await _publisherService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Chỉnh sửa nhà xuất bản";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa nhà xuất bản.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var publisher = await _publisherService.GetAsync(id);
        if (publisher == null)
            return NotFound();

        ViewBag.InUse = await _publisherService.InUseAsync(id);
        return View(publisher);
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
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var publisher = await _publisherService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _publisherService.InUseAsync(id);
            return View(publisher);
        }
    }
}
