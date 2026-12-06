using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.WebApp.Controllers;

public partial class BookController
{
    [HttpGet]
    public async Task<IActionResult> Receive(int? bookId)
    {
        var vm = new AcquisitionBatchPageViewModel { PrefillBookId = bookId };
        if (bookId.HasValue && bookId.Value > 0)
            vm.Items.Add(new AcquisitionBatchItemInputDto { BookId = bookId.Value });
        await LoadReceiptOptions(vm);
        ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
        ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
        ViewBag.Title = "Lập phiếu nhập sách";
        return View("Receive", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(AcquisitionBatchPageViewModel data)
    {
        ViewBag.Title = "Lập phiếu nhập sách";
        if (!ModelState.IsValid)
        {
            await LoadReceiptOptions(data);
            ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
            ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
            return View("Receive", data);
        }
        try
        {
            var result = await batchService.CreateAsync(data);
            return RedirectToAction(nameof(ReceiveSuccess), new { batchId = result.BatchId });
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadReceiptOptions(data);
            ViewBag.Publishers = (await publishers.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.PublisherName).ToList();
            ViewBag.Languages = (await languages.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LanguageName).ToList();
            return View("Receive", data);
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
        return Json(result.Items.Where(x => x.IsActive).Select(x => new { id = x.BookId, title = x.Title, isbn = x.ISBN, authors = x.AuthorsSummary }));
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
                Title = data.Title.Trim(), ISBN = string.IsNullOrWhiteSpace(data.ISBN) ? null : data.ISBN.Trim(),
                PublisherId = data.PublisherId, LanguageId = data.LanguageId, PublicationYear = data.PublicationYear
            });
            return Ok(new { id, title = data.Title.Trim(), isbn = data.ISBN });
        }
        catch (BusinessException ex) { return BadRequest(new { message = ex.Message }); }
    }

    private async Task LoadReceiptOptions(AcquisitionBatchPageViewModel vm)
    {
        vm.Locations = (await locations.ListAsync()).Where(x => x.IsActive).OrderBy(x => x.LocationCode).ToList();
        if (vm.Items.Count > 0)
        {
            var found = new List<BookListDto>();
            foreach (var id in vm.Items.Select(x => x.BookId).Where(x => x > 0).Distinct())
            {
                try
                {
                    var book = await bookService.GetRequiredAsync(id);
                    found.Add(new BookListDto
                    {
                        BookId = book.BookId, Title = book.Title, ISBN = book.ISBN, IsActive = book.IsActive,
                        AuthorsSummary = book.AuthorsSummary, PublisherName = book.PublisherName
                    });
                }
                catch (BusinessException) { }
            }
            vm.Books = found;
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReceiveSuccess(int batchId)
    {
        try
        {
            var lines = await batchService.GetByBatchIdAsync(batchId);
            if (lines.Count == 0)
                throw new BusinessException("Không tìm thấy phiếu nhập.");

            var vm = new ReceiptPrintViewModel
            {
                BatchId = batchId,
                BatchCode = lines[0].BatchCode
            };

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
            return View("ReceiveSuccess", vm);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Receive));
        }
    }

    [HttpGet]
    public async Task<IActionResult> PrintReceiptLabels(int batchId, int? bookId)
    {
        try
        {
            var lines = await batchService.GetByBatchIdAsync(batchId);
            if (lines.Count == 0)
                throw new BusinessException("Không tìm thấy phiếu nhập.");

            var selectedLines = bookId.HasValue
                ? lines.Where(x => x.BookId == bookId.Value).ToList()
                : lines.ToList();

            if (selectedLines.Count == 0)
                throw new BusinessException("Đầu sách không thuộc phiếu nhập này.");

            var groups = new List<PrintLabelGroupViewModel>();
            foreach (var lineGroup in selectedLines.GroupBy(x => x.BookId))
            {
                var book = await bookService.GetRequiredAsync(lineGroup.Key);
                var copies = await copyService.GetByBookIdAsync(lineGroup.Key);
                var groupCopies = copies
                    .Where(x => x.BatchId == batchId)
                    .DistinctBy(x => x.BookCopyId)
                    .OrderBy(x => x.BookCopyId)
                    .ToList();

                groups.Add(new PrintLabelGroupViewModel
                {
                    BookId = lineGroup.Key,
                    BookTitle = book.Title,
                    Copies = groupCopies
                });
            }

            var copiesToPrint = groups.SelectMany(x => x.Copies).ToList();

            if (copiesToPrint.Count == 0)
                throw new BusinessException("Không tìm thấy bản sao thuộc phiếu nhập này.");

            var vm = new PrintLabelsViewModel
            {
                BookId = selectedLines[0].BookId,
                BookTitle = $"Phiếu {lines[0].BatchCode}",
                Copies = copiesToPrint,
                Groups = groups
            };

            ViewBag.Title = $"In tem mã vạch - Phiếu {lines[0].BatchCode}";
            ViewBag.BackUrl = Url.Action(nameof(ReceiveSuccess), new { batchId });
            return View("PrintLabels", vm);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(ReceiveSuccess), new { batchId });
        }
    }
}
