using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

/// <summary>
/// Quản lý loại bạn đọc và hiển thị lỗi nghiệp vụ trên form hoặc danh sách.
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
        return View("Edit", new MemberType { MaxActiveLoans = 3, LoanPeriodDays = 14, RenewalDays = 14, MaxRenewals = 0, AllowDuplicateBook = false, IsActive = true });
    }

    /// <summary>
    /// Nhận dữ liệu từ form và bổ sung loại bạn đọc.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberType data)
    {
        ViewBag.Title = "Bổ sung loại bạn đọc";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _memberTypeService.AddAsync(data);
            TempData["SuccessMessage"] = "Bổ sung loại bạn đọc thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị form chỉnh sửa thông tin loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var memberType = await _memberTypeService.GetRequiredAsync(id);
            ViewBag.Title = "Chỉnh sửa loại bạn đọc";
            return View("Edit", memberType);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Cập nhật thông tin loại bạn đọc.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MemberType data)
    {
        ViewBag.Title = "Chỉnh sửa loại bạn đọc";
        if (!ModelState.IsValid) return View("Edit", data);

        try
        {
            await _memberTypeService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật thông tin loại bạn đọc thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View("Edit", data);
        }
    }

    /// <summary>
    /// Hiển thị trang xác nhận xóa loại bạn đọc.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var memberType = await _memberTypeService.GetRequiredAsync(id);
            ViewBag.InUse = await _memberTypeService.InUseAsync(id);
            return View(memberType);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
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
            TempData["SuccessMessage"] = "Xóa loại bạn đọc thành công!";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
