using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.WebApp.Helpers;

namespace SLib23T1080015.WebApp.Controllers;

public partial class BookController(
    BookService bookService,
    BookCopyService copyService,
    IAuthorRepository authors,
    ICategoryRepository categories,
    IPublisherRepository publishers,
    ILanguageRepository languages,
    ILocationRepository locations,
    AcquisitionBatchService batchService,
    LoanService loanService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(BookSearchFilter filter)
    {
        filter.PageIndex = Math.Max(filter.PageIndex, 1);
        filter.PageSize = filter.PageSize is 10 or 20 or 50 ? filter.PageSize : 10;

        var result = await bookService.SearchAsync(filter);

        ViewBag.Result = new PagedResult<BookListDto>
        {
            Items = result.Items.ToList(),
            TotalCount = result.TotalCount,
            PageIndex = filter.PageIndex,
            PageSize = filter.PageSize
        };
        ViewBag.Filter = filter;

        if (string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return PartialView("_BookListTable", result.Items);
        }

        ViewBag.Authors = await authors.ListAsync();
        ViewBag.Categories = await categories.ListAsync();
        ViewBag.Publishers = await publishers.ListAsync();
        ViewBag.Languages = await languages.ListAsync();
        ViewBag.Filter = filter;
        ViewBag.Title = "Quản lý sách";

        return View(result.Items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadBasicOptions();
        ViewBag.Title = "Bổ sung đầu sách";
        return View("Create", new BookEditDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookEditDto data, string? submitAction)
    {
        ViewBag.Title = "Bổ sung đầu sách";

        if (!ModelState.IsValid)
        {
            await LoadBasicOptions();
            return View("Create", data);
        }

        try
        {
            var id = await bookService.AddAsync(data);

            if (string.Equals(submitAction, "save_and_edit", StringComparison.OrdinalIgnoreCase))
            {
                TempData["SuccessMessage"] = "Đã tạo đầu sách mới! Hãy bổ sung tác giả, thể loại và thông tin chi tiết.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["SuccessMessage"] = $"Đã thêm đầu sách \"{data.Title}\" thành công.";
            TempData["LastCreatedBookId"] = id;
            TempData["LastCreatedBookTitle"] = data.Title;

            return RedirectToAction(nameof(Create));
        }
        catch (BusinessException ex)
        {
            ModelState.AddBusinessError(ex);
            await LoadBasicOptions();
            return View("Create", data);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var book = await bookService.GetRequiredAsync(id);
            var dto = new BookEditDto
            {
                BookId = book.BookId,
                Title = book.Title,
                Subtitle = book.Subtitle,
                ISBN = book.ISBN,
                PublisherId = book.PublisherId,
                LanguageId = book.LanguageId,
                PublicationYear = book.PublicationYear,
                Edition = book.Edition,
                Description = book.Description,
                PageCount = book.PageCount,
                CoverImagePath = book.CoverImagePath,
                SelectedAuthorIds = book.AuthorIds,
                SelectedCategoryIds = book.CategoryIds
            };

            await LoadOptions(dto);
            ViewBag.Title = "Chỉnh sửa đầu sách";

            return View(dto);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditDto data)
    {
        data.BookId = id;
        ViewBag.Title = "Chỉnh sửa đầu sách";

        if (!ModelState.IsValid)
        {
            await LoadOptions(data);
            return View(data);
        }

        try
        {
            await bookService.UpdateAsync(data);
            TempData["SuccessMessage"] = "Cập nhật đầu sách thành công!";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessException ex)
        {
            ModelState.AddBusinessError(ex);
            await LoadOptions(data);
            return View(data);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, int? batchId)
    {
        try
        {
            var model = await bookService.GetRequiredAsync(id);
            model.Batches = (await batchService.GetByBookIdAsync(id)).ToList();

            ViewBag.Locations = (await locations.ListAsync())
                .Where(x => x.IsActive)
                .OrderBy(x => x.LocationCode)
                .ToList();

            ViewBag.InitialBatchId = batchId;
            ViewBag.InitialBatchCode = batchId.HasValue
                ? model.Batches.FirstOrDefault(x => x.BatchId == batchId.Value)?.BatchCode
                : null;
            ViewBag.Title = "Chi tiết đầu sách";
            return View(model);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await bookService.DeleteAsync(id);
            TempData["SuccessMessage"] = "Đã ẩn đầu sách.";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = WebUserRoles.Administrator)]
    public async Task<IActionResult> DeletePermanent(int[] bookIds)
    {
        if (bookIds is null || bookIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Vui lòng chọn ít nhất một đầu sách để xóa vĩnh viễn.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var (deleted, blocked) = await bookService.DeletePermanentAsync(bookIds);
            if (deleted > 0 && blocked > 0)
                TempData["SuccessMessage"] = $"Đã xóa vĩnh viễn {deleted} đầu sách; bỏ qua {blocked} đầu sách do đã phát sinh dữ liệu mượn trả.";
            else if (deleted > 0)
                TempData["SuccessMessage"] = $"Đã xóa vĩnh viễn {deleted} đầu sách.";
            else
                TempData["ErrorMessage"] = "Không thể xóa vĩnh viễn vì đầu sách đã phát sinh dữ liệu mượn trả hoặc đang có bản sao được mượn/đặt trước.";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, string? returnUrl = null)
    {
        try
        {
            await bookService.RestoreAsync(id);
            TempData["SuccessMessage"] = "Đã bỏ ẩn đầu sách.";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadBasicOptions()
    {
        ViewBag.Publishers = (await publishers.ListAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.PublisherName)
            .ToList();

        ViewBag.Languages = (await languages.ListAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.LanguageName)
            .ToList();
    }

    private async Task LoadOptions(BookEditDto? data = null)
    {
        ViewBag.Authors = (await authors.ListAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.AuthorName)
            .ToList();

        ViewBag.Categories = (await categories.ListAsync())
            .Where(x => x.IsActive)
            .OrderBy(x => x.CategoryName)
            .ToList();

        await LoadBasicOptions();
    }
}
