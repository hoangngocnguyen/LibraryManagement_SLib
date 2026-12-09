using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.WebApp.Helpers;

namespace SLib23T1080015.WebApp.Controllers;

public class AcquisitionController(
    ILogger<AcquisitionController> logger,
    AcquisitionBatchService batchService,
    BookService bookService,
    ILocationRepository locations,
    IPublisherRepository publishers,
    ILanguageRepository languages,
    SystemSettingService settings) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AcquisitionSearchFilter filter)
    {
        filter ??= new AcquisitionSearchFilter();
        filter.PageIndex = Math.Max(1, filter.PageIndex);
        filter.PageSize = filter.PageSize is 10 or 20 or 50 ? filter.PageSize : 10;

        PagedResult<AcquisitionListDto> result;
        try
        {
            result = await batchService.SearchAsync(filter);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            result = new PagedResult<AcquisitionListDto>
            {
                Items = [],
                TotalCount = 0,
                PageIndex = 1,
                PageSize = filter.PageSize
            };
        }

        ViewBag.Filter = filter;
        ViewBag.Result = result;
        ViewBag.Title = "Quản lý phiếu nhập sách";

        if (string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return PartialView("_AcquisitionListTable", result.Items);
        }

        return View(result.Items);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var detail = await batchService.GetDetailRequiredAsync(id);
            ViewBag.Title = $"Chi tiết phiếu nhập {detail.BatchCode}";
            return View(detail);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Receive(int? bookId, string? returnUrl = null, int? returnBookId = null)
    {
        var vm = new AcquisitionBatchPageViewModel
        {
            MaxQuantityPerItem = await settings.GetIntAsync("Acquisition.MaxQuantityPerItem", 2000),
            MaxItemsPerBatch = await settings.GetIntAsync("Acquisition.MaxItemsPerBatch", 100),
            PrefillBookId = bookId,
            ReturnUrl = GetLocalReturnUrl(returnUrl),
            ReturnBookId = returnBookId > 0 ? returnBookId : null
        };
        if (bookId.HasValue && bookId.Value > 0)
            vm.Items.Add(new AcquisitionBatchItemInputDto { BookId = bookId.Value });

        await LoadReceiptOptions(vm);
        ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
        ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
        ViewBag.Title = "Lập phiếu nhập sách";
        return View("~/Views/Book/Receive.cshtml", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(AcquisitionBatchPageViewModel data)
    {
        data.ReturnUrl = GetLocalReturnUrl(data.ReturnUrl);
        if (data.ReturnUrl is null)
            data.ReturnBookId = null;
        else if (data.ReturnBookId is <= 0)
            data.ReturnBookId = null;

        ViewBag.Title = "Lập phiếu nhập sách";
        if (!ModelState.IsValid)
        {
            await LoadReceiptOptions(data);
            ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
            ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
            return View("~/Views/Book/Receive.cshtml", data);
        }

        try
        {
            if (int.TryParse(User.GetUserData()?.UserId, out var employeeId) && employeeId > 0)
                data.EmployeeId = employeeId;

            var result = await batchService.CreateAsync(data);
            return RedirectToAction(nameof(ReceiveSuccess), new
            {
                batchId = result.BatchId,
                returnUrl = data.ReturnUrl,
                returnBookId = data.ReturnBookId
            });
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadReceiptOptions(data);
            ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
            ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
            return View("~/Views/Book/Receive.cshtml", data);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi lưu phiếu nhập sách với {LineCount} dòng.", data.Items.Count);
            ModelState.AddModelError(string.Empty, "Không thể lưu phiếu nhập lúc này. Giao dịch đã được hủy; vui lòng thử lại hoặc báo quản trị viên nếu lỗi tiếp tục.");
            await LoadReceiptOptions(data);
            ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
            ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
            return View("~/Views/Book/Receive.cshtml", data);
        }
    }

    [HttpGet]
    public async Task<IActionResult> FindBooks(string? q)
    {
        var result = await bookService.SearchAsync(new BookSearchFilter
        {
            SearchKeyword = q,
            PageIndex = 1,
            PageSize = 20
        });

        return Json(result.Items.Where(x => x.IsActive).Select(x => new
        {
            id = x.BookId,
            title = x.Title,
            isbn = x.ISBN,
            authors = x.AuthorsSummary
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreateBook([FromForm] QuickCreateBookDto data)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault() ?? "Thông tin đầu sách không hợp lệ." });

        try
        {
            var id = await bookService.AddAsync(new BookEditDto
            {
                Title = data.Title.Trim(),
                ISBN = string.IsNullOrWhiteSpace(data.ISBN) ? null : data.ISBN.Trim(),
                PublisherId = data.PublisherId,
                LanguageId = data.LanguageId,
                PublicationYear = data.PublicationYear
            });

            return Ok(new { id, title = data.Title.Trim(), isbn = data.ISBN });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReceiveSuccess(int batchId, string? returnUrl = null, int? returnBookId = null)
    {
        try
        {
            var lines = await batchService.GetByBatchIdAsync(batchId);
            if (lines.Count == 0)
                throw new BusinessException("Không tìm thấy phiếu nhập.");

            var vm = new ReceiptPrintViewModel
            {
                BatchId = batchId,
                BatchCode = lines[0].BatchCode,
                ReturnUrl = GetLocalReturnUrl(returnUrl),
                ReturnBookId = returnBookId > 0 && lines.Any(line => line.BookId == returnBookId)
                    ? returnBookId
                    : null
            };

            if (vm.ReturnBookId.HasValue)
            {
                ViewBag.BackUrl = Url.Action("Details", "Book", new { id = vm.ReturnBookId, batchId });
                ViewBag.ReturnsToBook = true;
            }
            else
            {
                ViewBag.BackUrl = vm.ReturnUrl ?? Url.Action(nameof(Index));
                ViewBag.ReturnsToBook = false;
            }

            foreach (var line in lines)
            {
                var book = await bookService.GetRequiredAsync(line.BookId);
                vm.Items.Add(new ReceiptPrintItemViewModel
                {
                    BookId = line.BookId,
                    BookTitle = book.Title,
                    CopyCount = line.Quantity
                });
                vm.TotalCopies += line.Quantity;
            }

            ViewBag.Title = "Phiếu nhập đã lưu";
            return View("~/Views/Book/ReceiveSuccess.cshtml", vm);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Receive));
        }
    }

    private async Task LoadReceiptOptions(AcquisitionBatchPageViewModel vm)
    {
        vm.MaxQuantityPerItem = await settings.GetIntAsync("Acquisition.MaxQuantityPerItem", 2000);
        vm.MaxItemsPerBatch = await settings.GetIntAsync("Acquisition.MaxItemsPerBatch", 100);
        vm.Locations = (await locations.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LocationCode).ToList();

        if (vm.Items.Count == 0)
            return;

        var found = new List<BookListDto>();
        foreach (var id in vm.Items.Select(x => x.BookId).Where(x => x > 0).Distinct())
        {
            try
            {
                var book = await bookService.GetRequiredAsync(id);
                found.Add(new BookListDto
                {
                    BookId = book.BookId,
                    Title = book.Title,
                    ISBN = book.ISBN,
                    IsActive = book.IsActive,
                    AuthorsSummary = book.AuthorsSummary,
                    PublisherName = book.PublisherName
                });
            }
            catch (BusinessException) { }
        }
        vm.Books = found;
    }

    private string? GetLocalReturnUrl(string? returnUrl)
        => !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
}
