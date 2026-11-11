using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý loại bạn đọc (Clean Controller: không try/catch, không if kiểm tra dữ liệu).
/// Bắt lỗi tự động thông qua BusinessExceptionFilter.
/// </summary>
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
        await _memberTypeService.AddAsync(data);
        TempData["SuccessMessage"] = "Bổ sung loại bạn đọc thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var memberType = await _memberTypeService.GetRequiredAsync(id);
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
        await _memberTypeService.UpdateAsync(data);
        TempData["SuccessMessage"] = "Cập nhật loại bạn đọc thành công!";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var memberType = await _memberTypeService.GetRequiredAsync(id);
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
        await _memberTypeService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Xóa loại bạn đọc thành công!";
        return RedirectToAction(nameof(Index));
    }
}
