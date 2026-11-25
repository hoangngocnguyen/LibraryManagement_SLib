using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;
using System.Security.Claims;

namespace SLib23T1080015.WebApp.Controllers;

[Authorize(Roles = WebUserRoles.Administrator)]
public class EmployeeController(EmployeeService service) : Controller
{
    public async Task<IActionResult> Index(string? keyword)
    {
        ViewBag.Keyword = keyword;
        return View(await service.ListAsync(keyword));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Title = "Thêm nhân viên";
        ViewBag.AllRoles = await service.GetAllRolesAsync();
        return View("Edit", new EmployeeEditDto { IsWorking = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeEditDto data)
    {
        ViewBag.Title = "Thêm nhân viên";
        if (!ModelState.IsValid)
        {
            ViewBag.AllRoles = await service.GetAllRolesAsync();
            return View("Edit", data);
        }
        try
        {
            await service.CreateEmployeeAsync(data);
            TempData["SuccessMessage"] = "Thêm nhân viên thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            ViewBag.AllRoles = await service.GetAllRolesAsync();
            return View("Edit", data);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var employee = await service.GetRequiredAsync(id);
            ViewBag.Title = "Chỉnh sửa nhân viên";
            ViewBag.AllRoles = await service.GetAllRolesAsync();
            var dto = new EmployeeEditDto
            {
                EmployeeId = employee.EmployeeId,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                DateOfBirth = employee.DateOfBirth,
                Email = employee.Email,
                Phone = employee.Phone,
                Address = employee.Address,
                IsWorking = employee.IsWorking,
                SelectedRoleIds = (await service.GetRoleIdsByEmployeeIdAsync(id)).ToList()
            };
            return View(dto);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EmployeeEditDto data)
    {
        ViewBag.Title = "Chỉnh sửa nhân viên";
        if (!ModelState.IsValid)
        {
            ViewBag.AllRoles = await service.GetAllRolesAsync();
            return View(data);
        }
        try
        {
            await service.UpdateEmployeeAsync(data);
            TempData["SuccessMessage"] = "Cập nhật nhân viên thành công!";
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            ViewBag.AllRoles = await service.GetAllRolesAsync();
            return View(data);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id, bool isWorking)
    {
        try
        {
            if (id == User.GetEmployeeId()) throw new BusinessException("Không thể tự khóa tài khoản đang đăng nhập.");
            await service.UpdateStatusAsync(id, isWorking);
            TempData["SuccessMessage"] = "Cập nhật trạng thái nhân viên thành công!";
        }
        catch (BusinessException ex) { TempData["ErrorMessage"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}

internal static class ClaimsPrincipalExtensions
{
    public static int GetEmployeeId(this ClaimsPrincipal principal)
        => int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
