using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.DependencyInjection;
using SLib23T1080015.BusinessLayer.Common;

namespace SLib23T1080015.WebApp.Filters
{
    /// <summary>
    /// Bộ lọc toàn cục bắt BusinessException.
    /// - Form POST: nạp lỗi vào ModelState và hiển thị lại form kèm lỗi cạnh từng ô.
    /// - Xóa / Không tìm thấy / Thao tác khác: chuyển hướng về trang Index kèm TempData["ErrorMessage"].
    /// </summary>
    public class BusinessExceptionFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executed = await next();
            if (executed.Exception is not BusinessException ex) return; // Bỏ qua nếu không phải BusinessException
            if (context.Controller is not Controller controller) return;

            executed.ExceptionHandled = true;

            // Form POST: hiển thị lại form kèm lỗi, giữ nguyên dữ liệu đã nhập
            var model = context.ActionArguments.Values
                .FirstOrDefault(v => v is not null && v is not string && v is not IFormFile && v.GetType().IsClass);

            if (HttpMethods.IsPost(context.HttpContext.Request.Method) && model is not null && ex is not NotFoundException)
            {
                foreach (var e in ex.Errors)
                {
                    controller.ModelState.AddModelError(e.Field, e.Message);
                }

                // Tự động kiểm tra view: nếu action Create dùng chung form Edit.cshtml thì tự động fallback
                var actionName = context.RouteData.Values["action"]?.ToString();
                var viewEngine = context.HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
                var actionView = !string.IsNullOrEmpty(actionName) ? viewEngine.FindView(context, actionName, false) : null;

                if (actionView == null || !actionView.Success)
                {
                    var editView = viewEngine.FindView(context, "Edit", false);
                    if (editView.Success)
                    {
                        executed.Result = controller.View("Edit", model);
                        return;
                    }
                }

                executed.Result = controller.View(model);
                return;
            }

            // Với NotFoundException hoặc lỗi xóa (ràng buộc dữ liệu), quay lại danh sách kèm thông báo
            controller.TempData["ErrorMessage"] = ex.Message;
            executed.Result = controller.RedirectToAction("Index");
        }
    }
}
