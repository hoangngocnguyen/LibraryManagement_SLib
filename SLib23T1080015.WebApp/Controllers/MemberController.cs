using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.WebApp.Controllers;

public class MemberController(MemberService service, SystemSettingService settings) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(MemberSearchFilter filter)
    {
        ViewBag.MemberTypes = await service.GetActiveTypesAsync();
        ViewBag.Title = "Quản lý độc giả";
        ViewBag.Filter = filter;
        return View(await service.SearchAsync(filter));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Title = "Đăng ký thẻ độc giả"; await LoadTypes();
        var months = await settings.GetIntAsync("Member.DefaultCardValidityMonths", 12);
        return View("Edit", new MemberEditDto { ExpiredAt = DateTime.Today.AddMonths(months) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberEditDto data)
    {
        ViewBag.Title = "Đăng ký thẻ độc giả";
        if (!ModelState.IsValid) { await LoadTypes(); return View("Edit", data); }
        try { var id = await service.CreateAsync(data); TempData["SuccessMessage"] = "Đăng ký thẻ độc giả thành công."; return RedirectToAction(nameof(Details), new { id }); }
        catch (BusinessException ex) { ModelState.AddModelError(ex.Field, ex.Message); await LoadTypes(); return View("Edit", data); }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Member m;
        try { m = await service.GetRequiredAsync(id); }
        catch (BusinessException ex) { TempData["ErrorMessage"] = ex.Message; return RedirectToAction(nameof(Index)); }
        ViewBag.Title = "Chỉnh sửa thông tin độc giả"; await LoadTypes(m.MemberTypeId);
        return View(new MemberEditDto { MemberId = m.MemberId, MemberCode = m.MemberCode, MemberTypeId = m.MemberTypeId, FullName = m.FullName, DateOfBirth = m.DateOfBirth, Gender = m.Gender, Email = m.Email, Phone = m.Phone, Address = m.Address, Organization = m.Organization, ExpiredAt = m.ExpiredAt, MemberStatus = m.MemberStatus, Notes = m.Notes });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MemberEditDto data)
    {
        ViewBag.Title = "Chỉnh sửa thông tin độc giả"; data.MemberId = id;
        ModelState.Remove(nameof(data.MemberCode));
        if (!ModelState.IsValid) { await LoadTypes(data.MemberTypeId); return View(data); }
        try { await service.UpdateAsync(id, data); TempData["SuccessMessage"] = "Cập nhật thông tin độc giả thành công."; return RedirectToAction(nameof(Details), new { id }); }
        catch (BusinessException ex) { ModelState.AddModelError(ex.Field, ex.Message); await LoadTypes(data.MemberTypeId); return View(data); }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var member = await service.GetDetailAsync(id); if (member == null) return NotFound();
        ViewBag.Title = "Hồ sơ độc giả"; return View(member);
    }

    [HttpGet]
    public async Task<IActionResult> PrintCard(int id)
    {
        var member = await service.GetDetailAsync(id);
        if (member == null) return NotFound();
        ViewBag.Title = "In thẻ độc giả";
        ViewBag.LibraryName = await settings.GetStringAsync("System.LibraryName", "THƯ VIỆN SLIB");
        return View(member);
    }

    [HttpGet]
    public async Task<IActionResult> PrintCards([FromQuery] int[]? memberIds)
    {
        var selectedIds = (memberIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToArray();
        if (selectedIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Vui lòng chọn ít nhất một độc giả để in thẻ.";
            return RedirectToAction(nameof(Index));
        }
        if (selectedIds.Length > 50)
        {
            TempData["ErrorMessage"] = "Mỗi lượt chỉ có thể in tối đa 50 thẻ.";
            return RedirectToAction(nameof(Index));
        }

        var loadedMembers = await service.GetCardPrintDetailsAsync(selectedIds);
        if (loadedMembers.Count == 0)
        {
            TempData["ErrorMessage"] = "Không tìm thấy độc giả nào trong danh sách đã chọn.";
            return RedirectToAction(nameof(Index));
        }

        var membersById = loadedMembers.ToDictionary(member => member.MemberId);
        var members = selectedIds.Where(membersById.ContainsKey).Select(id => membersById[id]).ToList();
        ViewBag.Title = "In thẻ độc giả";
        ViewBag.LibraryName = await settings.GetStringAsync("System.LibraryName", "THƯ VIỆN SLIB");
        return View("PrintCards", members);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus([FromBody] MemberStatusRequest request)
    {
        try { await service.ChangeStatusAsync(request.MemberId, request.Status, request.Reason); return Json(new { success = true, message = "Cập nhật trạng thái thẻ thành công." }); }
        catch (BusinessException ex) { return BadRequest(new { success = false, message = ex.Message }); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ExtendCard([FromBody] MemberExtendRequest request)
    {
        try { var date = await service.ExtendCardAsync(request.MemberId, request.Months, request.NewExpiredAt); return Json(new { success = true, message = "Gia hạn thẻ thành công.", expiredAt = date.ToString("yyyy-MM-dd"), displayDate = date.ToString("dd/MM/yyyy") }); }
        catch (BusinessException ex) { return BadRequest(new { success = false, message = ex.Message }); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try { await service.DeleteAsync(id); TempData["SuccessMessage"] = "Đã xóa độc giả."; }
        catch (BusinessException ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadTypes(int? selected = null)
    {
        var types = (await service.GetActiveTypesAsync()).ToList();
        if (selected.HasValue && types.All(t => t.MemberTypeId != selected.Value))
        {
            var current = await service.GetTypeAsync(selected.Value);
            if (current != null) types.Add(current);
        }
        ViewBag.MemberTypes = new SelectList(types, "MemberTypeId", "TypeName", selected);
    }
}
