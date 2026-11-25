using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.WebApp.Controllers;

public class AccountController(EmployeeService service) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginDto { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginDto data)
    {
        if (!ModelState.IsValid)
        {
            return View(data);
        }

        try
        {
            var employee = await service.AuthenticateAsync(data.Email, data.Password);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, employee!.EmployeeId.ToString()),
                new(ClaimTypes.Name, $"{employee.LastName} {employee.FirstName}".Trim()),
                new(ClaimTypes.Email, employee.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var properties = new AuthenticationProperties
            {
                IsPersistent = data.RememberMe,
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                properties);

            if (!string.IsNullOrWhiteSpace(data.ReturnUrl) && Url.IsLocalUrl(data.ReturnUrl))
            {
                return LocalRedirect(data.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(data);
        }
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        try
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var employee = await service.GetRequiredAsync(id);
            ViewBag.Employee = employee;
            return View();
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Login));
        }
    }

    [Authorize, HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordDto());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto data)
    {
        if (!ModelState.IsValid)
        {
            return View(data);
        }

        try
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await service.ChangePasswordAsync(id, data.CurrentPassword, data.NewPassword, data.ConfirmPassword);
            TempData["SuccessMessage"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Index", "Home");
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
            return View(data);
        }
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => View();
}