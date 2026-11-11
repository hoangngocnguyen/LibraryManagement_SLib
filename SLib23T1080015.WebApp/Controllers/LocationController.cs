using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

public class LocationController(LocationService _locationService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var locations = await _locationService.ListAsync();
        return View(locations);
    }

    /// <summary>
    /// Hiển thị form bổ sung vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung vị trí lưu trữ";
        return View("Edit", new Location { IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung vị trí lưu trữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Location data)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Bổ sung vị trí lưu trữ";
            return View("Edit", data);
        }

        try
        {
            await _locationService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Bổ sung vị trí lưu trữ";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var location = await _locationService.GetAsync(id);
        if (location == null)
            return RedirectToAction(nameof(Index));

        ViewBag.Title = "Chỉnh sửa vị trí lưu trữ";
        return View("Edit", location);
    }

    /// <summary>
    /// Cập nhật thông tin vị trí lưu trữ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Location data)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Chỉnh sửa vị trí lưu trữ";
            return View("Edit", data);
        }

        try
        {
            await _locationService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Chỉnh sửa vị trí lưu trữ";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa vị trí lưu trữ.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var location = await _locationService.GetAsync(id);
        if (location == null)
            return NotFound();

        ViewBag.InUse = await _locationService.InUseAsync(id);
        return View(location);
    }

    /// <summary>
    /// Xử lý xóa vị trí lưu trữ.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _locationService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var location = await _locationService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _locationService.InUseAsync(id);
            return View(location);
        }
    }
}
