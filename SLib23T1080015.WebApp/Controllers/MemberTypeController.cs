using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

public class MemberTypeController(MemberTypeService _memberTypeService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var memberTypes = await _memberTypeService.ListAsync();
        return View(memberTypes);
    }

    /// <summary>
    /// Hiển thị form bổ sung loại bạn đọc.
    /// </summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Bổ sung loại bạn đọc";
        return View("Edit", new MemberType
        {
            MaxActiveLoans = 3,
            LoanPeriodDays = 14,
            MaxRenewals = 0,
            IsActive = true
        });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung loại bạn đọc.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberType data)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Bổ sung loại bạn đọc";
            return View("Edit", data);
        }

        try
        {
            await _memberTypeService.AddAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Bổ sung loại bạn đọc";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var memberType = await _memberTypeService.GetAsync(id);
        if (memberType == null)
            return RedirectToAction(nameof(Index));

        ViewBag.Title = "Chỉnh sửa loại bạn đọc";
        return View("Edit", memberType);
    }

    /// <summary>
    /// Cập nhật thông tin loại bạn đọc.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MemberType data)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Title = "Chỉnh sửa loại bạn đọc";
            return View("Edit", data);
        }

        try
        {
            await _memberTypeService.UpdateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Title = "Chỉnh sửa loại bạn đọc";
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var memberType = await _memberTypeService.GetAsync(id);
        if (memberType == null)
            return NotFound();

        ViewBag.InUse = await _memberTypeService.InUseAsync(id);
        return View(memberType);
    }

    /// <summary>
    /// Xử lý xóa loại bạn đọc.
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _memberTypeService.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var memberType = await _memberTypeService.GetAsync(id);
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.InUse = await _memberTypeService.InUseAsync(id);
            return View(memberType);
        }
    }
}
