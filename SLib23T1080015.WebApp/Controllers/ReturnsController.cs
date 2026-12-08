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
        public async Task<IActionResult> Index(string? searchKeyword)
        {
            var recentReturns = await _loanRepo.GetRecentReturnsAsync(20, searchKeyword);
            var recoveryLoans = await _loanRepo.SearchAsync(new LoanSearchFilter
            {
                SearchKeyword = searchKeyword,
                LoanStatus = DatabaseConstant.LOANS_LOANSTATUS_ACTIVE,
                PageIndex = 1,
                PageSize = 50
            });
            ViewBag.SearchKeyword = searchKeyword;
            ViewBag.RecoveryLoans = recoveryLoans.Items;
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

                await _loanService.ReturnSingleItemAsync(new ReturnBookItemDto
                {
                    LoanItemId = activeItem.LoanItemId,
                    ItemStatus = DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED,
                    ReturnCondition = DatabaseConstant.LOANITEMS_RETURNCONDITION_GOOD,
                    Notes = "Trả nhanh tại quầy."
                });

                var overdueDays = activeItem.OverdueDays;
                return Json(new
                {
                    success = true,
                    message = overdueDays > 0
                        ? $"Đã nhận trả {activeItem.BookTitle}. Sách quá hạn {overdueDays} ngày."
                        : $"Đã nhận trả {activeItem.BookTitle} đúng hạn.",
                    returnItem = activeItem
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View("Error!");
    }
}
