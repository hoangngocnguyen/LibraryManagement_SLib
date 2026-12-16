using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.WebApp.Controllers
{
    [Route("[controller]")]
    public class ReturnsController : Controller
    {
        private readonly ILogger<ReturnsController> _logger;
        private readonly ILoanRepository _loanRepo;
        private readonly LoanService _loanService;

        public ReturnsController(ILogger<ReturnsController> logger, ILoanRepository loanRepo, LoanService loanService)
        {
            _logger = logger;
            _loanRepo = loanRepo;
            _loanService = loanService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? searchKeyword, string? sortBy, string? sortDirection, int pageIndex = 1, int pageSize = 10, string? activeTab = null, int activePageIndex = 1, int activePageSize = 10)
        {
            pageSize = pageSize switch { 20 => 20, 50 => 50, _ => 10 };
            activePageSize = activePageSize switch { 20 => 20, 50 => 50, _ => 10 };
            var recentReturns = await _loanRepo.GetRecentReturnsAsync(pageIndex, pageSize, searchKeyword);
            var normalizedSortBy = sortBy?.ToLowerInvariant() switch
            {
                "barcode" => "barcode",
                "booktitle" => "bookTitle",
                "membername" => "memberName",
                "loancode" => "loanCode",
                "dueat" => "dueAt",
                _ => "dueAt"
            };
            var activeItems = await _loanRepo.GetActiveReturnItemsAsync(searchKeyword, normalizedSortBy, sortDirection, activePageIndex, activePageSize);
            var today = DateTime.Today;
            foreach (var item in activeItems.Items)
            {
                var eligibility = _loanService.CheckRenewalEligibility(
                    DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED, item.DueAt, item.RenewalCount,
                    item.MaxRenewals, item.RenewalDays, today);
                item.CanRenew = eligibility.CanRenew;
                item.RenewalDisabledReason = eligibility.Reason;
            }
            ViewBag.SearchKeyword = searchKeyword;
            ViewBag.ActiveItems = activeItems;
            ViewBag.SortBy = normalizedSortBy;
            ViewBag.SortDirection = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
            ViewBag.ActiveTab = string.Equals(activeTab, "recentReturns", StringComparison.OrdinalIgnoreCase) ? "recentReturns" : "activeItems";
            return View(recentReturns);
        }

        [HttpPost("QuickReturn")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickReturn(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return Json(new { success = false, message = "Vui lòng nhập hoặc quét mã vạch sách cần trả." });

            try
            {
                var activeItem = await _loanService.QuickScanBarcodeForReturnAsync(barcode.Trim());
                if (activeItem == null)
                    return Json(new { success = false, message = $"Mã sách '{barcode.Trim()}' hiện không có ai mượn hoặc đã được trả trước đó." });

                var eligibility = _loanService.CheckRenewalEligibility(activeItem.ItemStatus, activeItem.DueAt,
                    activeItem.RenewalCount, activeItem.MaxRenewals, activeItem.RenewalDays, DateTime.Today);
                activeItem.CanRenew = eligibility.CanRenew;
                activeItem.RenewalDisabledReason = eligibility.Reason;
                var overdueDays = activeItem.OverdueDays;
                return Json(new
                {
                    success = true,
                    message = overdueDays > 0
                        ? $"Sách quá hạn {overdueDays} ngày."
                        : "Sách đang trong hạn trả.",
                    returnItem = activeItem
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("ProcessItem")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessItem(ReturnBookItemDto dto)
        {
            try
            {
                if (dto.ItemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED &&
                    dto.ItemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST)
                    throw new ArgumentException("Thao tác xử lý sách không hợp lệ.");
                if (dto.ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST && string.IsNullOrWhiteSpace(dto.Notes))
                    throw new ArgumentException("Vui lòng nhập lý do báo mất sách.");

                await _loanService.ReturnSingleItemAsync(dto);
                return Json(new { success = true, message = dto.ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST
                    ? "Đã ghi nhận báo mất sách."
                    : "Đã ghi nhận trả sách." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("QuickRenew")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickRenew(int loanItemId)
        {
            try
            {
                int? employeeId = int.TryParse(User.GetUserData()?.UserId, out var id) && id > 0 ? id : null;
                var dueAt = await _loanService.RenewItemAsync(loanItemId, employeeId);
                return Json(new { success = true, message = $"Gia hạn thành công. Hạn trả mới: {dueAt:dd/MM/yyyy}." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View("Error!");
    }
}
