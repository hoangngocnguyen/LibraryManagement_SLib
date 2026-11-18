using Microsoft.AspNetCore.Mvc.ModelBinding;
using SLib23T1080015.BusinessLayer.Common;

namespace SLib23T1080015.WebApp.Helpers;

public static class ModelStateExtensions
{
    public static void AddBusinessError(this ModelStateDictionary modelState, BusinessException ex)
        => modelState.AddModelError(ex.Field, ex.Message);
}
