using Microsoft.AspNetCore.Mvc;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.WebApp.Controllers;

public partial class BookController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCopies(int bookId, AddBookCopiesDto data)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Thông tin nhập bản sao không hợp lệ.";
            return RedirectToAction(nameof(Details), new { id = bookId });
        }

        try
        {
            int? employeeId = int.TryParse(User.GetUserData()?.UserId, out var empId) && empId > 0 ? empId : null;
            var createdIds = await copyService.AddBatchAsync(bookId, data, employeeId);
            TempData["SuccessMessage"] = $"Đã nhập thành công {createdIds.Count} bản sao mới.";
            TempData["NewCopyIds"] = string.Join(",", createdIds);
            TempData["NewCopyCount"] = createdIds.Count;
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = bookId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCopy(int bookId, int id)
    {
        try
        {
            await copyService.DeleteAsync(bookId, id);
            TempData["SuccessMessage"] = "Đã xóa bản sao.";
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = bookId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCopyStatus([FromBody] UpdateBookCopyDto data)
    {
        if (data is null || data.BookId <= 0 || data.BookCopyId <= 0)
            return BadRequest(new { success = false, message = "Thông tin bản sao không hợp lệ." });

        try
        {
            await copyService.UpdateAsync(data);
            return Ok(new { success = true, message = "Cập nhật bản sao thành công." });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { success = false, message = ex.Message, field = ex.Field });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBatch([FromBody] UpdateAcquisitionBatchDto data)
    {
        if (data is null || data.BatchId <= 0 || data.BookId <= 0)
            return BadRequest(new { success = false, message = "Thông tin đợt nhập không hợp lệ." });

        try
        {
            await batchService.UpdateAsync(data);
            return Ok(new { success = true, message = "Cập nhật đợt nhập và đồng bộ bản sao thành công." });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { success = false, message = ex.Message, field = ex.Field });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkMoveLocation([FromBody] BulkMoveLocationDto data)
    {
        try
        {
            await copyService.BulkUpdateLocationAsync(data);
            return Ok(new { message = $"Đã chuyển vị trí cho {data.CopyIds.Count} bản sao." });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkUpdateState([FromBody] BulkUpdateCopyStateDto data)
    {
        try
        {
            await copyService.BulkUpdateStateAsync(data);
            return Ok(new { message = $"Đã cập nhật thông tin cho {data.CopyIds.Count} bản sao." });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkDeleteCopies([FromBody] BulkDeleteCopiesDto data)
    {
        try
        {
            var deleted = await copyService.BulkSoftDeleteAsync(data);
            return Ok(new { message = $"Đã xóa {deleted} bản sao." });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> PrintLabels(int bookId, string ids)
    {
        try
        {
            var book = await bookService.GetRequiredAsync(bookId);
            var idList = (ids ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var v) ? v : 0)
                .Where(v => v > 0)
                .Distinct()
                .ToList();

            if (idList.Count == 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn ít nhất một bản sao để in tem.";
                return RedirectToAction(nameof(Details), new { id = bookId });
            }

            var copiesToPrint = await copyService.GetByIdsAsync(bookId, idList);
            if (copiesToPrint.Count == 0)
            {
                TempData["ErrorMessage"] = "Không tìm thấy bản sao hợp lệ để in tem.";
                return RedirectToAction(nameof(Details), new { id = bookId });
            }

            var vm = new PrintLabelsViewModel
            {
                BookId = book.BookId,
                BookTitle = book.Title,
                ISBN = book.ISBN,
                Copies = copiesToPrint,
                Groups = new List<PrintLabelGroupViewModel>
                {
                    new() { BookId = book.BookId, BookTitle = book.Title, Copies = copiesToPrint }
                }
            };
            ViewBag.Title = $"In tem mã vạch - {book.Title}";
            return View(vm);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> CopyHistory(int bookId, int id)
    {
        try
        {
            var book = await bookService.GetRequiredAsync(bookId);
            var copy = await copyService.GetRequiredDetailAsync(bookId, id);
            ViewBag.CirculationHistory = await loanService.GetHistoryByBookCopyIdAsync(id);
            ViewBag.Book = book;
            ViewBag.Title = $"Lịch sử bản sao #{copy.Barcode}";
            return View(copy);
        }
        catch (BusinessException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id = bookId });
        }
    }
}
