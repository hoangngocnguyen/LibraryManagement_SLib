using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SLib23T1080015.BusinessLayer;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.WebApp.Models;

namespace SLib23T1080015.WebApp.Controllers
{
    [Route("[controller]")]
    public class BorrowingController : Controller
    {
        private readonly LoanService _loanService;
        private readonly ILoanRepository _loanRepo;
        private readonly IMemberRepository _memberRepo;
        private readonly IBookCopyRepository _bookCopyRepo;
        private readonly LibraryProfileOptions _libraryProfile;
        private readonly SystemSettingService _settings;

        public BorrowingController(LoanService loanService, ILoanRepository loanRepo,
            IMemberRepository memberRepo, IBookCopyRepository bookCopyRepo,
            IOptions<LibraryProfileOptions> libraryProfile, SystemSettingService settings)
        {
            _loanService = loanService;
            _loanRepo = loanRepo;
            _memberRepo = memberRepo;
            _bookCopyRepo = bookCopyRepo;
            _libraryProfile = libraryProfile.Value;
            _settings = settings;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] LoanSearchFilter filter)
        {
            filter ??= new LoanSearchFilter();
            filter.PageIndex = Math.Max(filter.PageIndex, 1);
            filter.PageSize = filter.PageSize is 10 or 20 or 50 ? filter.PageSize : 10;
            var (items, totalCount) = await _loanRepo.SearchAsync(filter);
            ViewBag.Filter = filter;
            ViewBag.TotalCount = totalCount;
            return View(new PagedResult<LoanListDto>
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize
            });
        }

        [HttpGet("Create")]
        public IActionResult Create() => View(new CreateLoanDto());

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateLoanDto dto)
        {
            try
            {
                var employeeId = User.GetEmployeeId();
                dto.EmployeeId = employeeId > 0 ? employeeId : null;
                var loanId = await _loanService.CreateLoanAsync(dto);
                TempData["SuccessMessage"] = "Lập phiếu mượn sách thành công!";
                return RedirectToAction("Details", new { id = loanId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                ViewBag.SelectedCopies = await _loanRepo.GetCopySelectionByIdsAsync(dto.BookCopyIds ?? new List<int>());
                return View(dto);
            }
        }

        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var detail = await _loanRepo.GetDetailAsync(id);
            if (detail != null)
            {
                var today = DateTime.Today;
                foreach (var item in detail.Items)
                {
                    var eligibility = _loanService.CheckRenewalEligibility(item.ItemStatus, item.DueAt,
                        item.RenewalCount, item.MaxRenewals, item.RenewalDays, today);
                    item.CanRenew = eligibility.CanRenew;
                    item.RenewalDisabledReason = eligibility.Reason;
                }
            }
            return detail == null ? NotFound() : View(detail);
        }

        [HttpGet("PrintSlip/{id}")]
        public async Task<IActionResult> PrintSlip(int id)
        {
            var loan = await _loanRepo.GetDetailAsync(id);
            if (loan == null) return NotFound();

            return View(new LoanPrintSlipViewModel
            {
                Loan = loan,
                LibraryName = await _settings.GetStringAsync("System.LibraryName", string.IsNullOrWhiteSpace(_libraryProfile.Name) ? "THƯ VIỆN SLIB" : _libraryProfile.Name.Trim()),
                LibraryAddress = _libraryProfile.Address,
                LibraryPhone = _libraryProfile.Phone
            });
        }

        [HttpPost("RenewItem")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenewItem(int loanItemId)
        {
            var item = await _loanRepo.GetItemByIdAsync(loanItemId);
            if (item == null) return NotFound();
            try
            {
                int? employeeId = int.TryParse(User.GetUserData()?.UserId, out var id) && id > 0 ? id : null;
                var dueAt = await _loanService.RenewItemAsync(loanItemId, employeeId);
                TempData["SuccessMessage"] = $"Gia hạn thành công. Hạn trả mới: {dueAt:dd/MM/yyyy}.";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction("Details", new { id = item.LoanId });
        }

        [HttpPost("ReturnItem")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnItem(ReturnBookItemDto dto, string? returnUrl = null)
        {
            var item = await _loanRepo.GetItemByIdAsync(dto.LoanItemId);
            try
            {
                var isLostReport = dto.ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST;
                if (!isLostReport && dto.ItemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED)
                    throw new ArgumentException("Thao tác trả sách không hợp lệ.");

                await _loanService.ReturnSingleItemAsync(dto);
                TempData["SuccessMessage"] = isLostReport
                    ? "Đã ghi nhận báo mất sách thành công!"
                    : "Đã ghi nhận trả sách thành công!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return item == null ? RedirectToAction("Index") : RedirectToAction("Details", new { id = item.LoanId });
        }

        [HttpPost("ReturnAll/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnAll(int id)
        {
            try
            {
                var detail = await _loanRepo.GetDetailAsync(id);
                if (detail == null) return NotFound();
                var items = detail.Items
                    .Where(i => i.ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED)
                    .Select(i => new ReturnBookItemDto
                    {
                        LoanItemId = i.LoanItemId,
                        ItemStatus = DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED,
                        ReturnCondition = i.CopyCondition,
                        Notes = "Trả hàng loạt từ chi tiết phiếu."
                    }).ToList();

                await _loanService.ReturnMultipleItemsAsync(new ReturnMultipleItemsDto { Items = items });
                TempData["SuccessMessage"] = "Đã trả tất cả các cuốn sách còn lại trong phiếu!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        [HttpGet("SearchMembers")]
        public async Task<IActionResult> SearchMembers(string? keyword)
        {
            var result = await _memberRepo.SearchAsync(new MemberSearchFilter
            {
                SearchKeyword = keyword,
                OnlyActive = null,
                PageIndex = 1,
                PageSize = 20
            });
            return Json(result.Items.Select(m => new
            {
                memberId = m.MemberId,
                memberCode = m.MemberCode,
                fullName = m.FullName,
                phone = m.Phone,
                email = m.Email,
                memberTypeName = m.MemberTypeName,
                expiredAt = m.ExpiredAt,
                memberStatus = m.MemberStatus,
                currentBorrowingCount = m.CurrentBorrowingCount
            }));
        }

        [HttpGet("CheckMember/{id}")]
        public async Task<IActionResult> CheckMember(int id)
        {
            var member = await _memberRepo.GetByIdAsync(id);
            var eligibility = await _loanService.CheckBorrowEligibilityAsync(id);
            if (member == null) return Json(new { eligible = false, error = "Không tìm thấy bạn đọc." });
            var memberType = await _memberRepo.GetMemberTypeAsync(member.MemberTypeId);
            return Json(new
            {
                eligible = eligibility.Eligible,
                error = eligibility.ErrorMessage,
                memberId = member.MemberId,
                memberCode = member.MemberCode,
                fullName = member.FullName,
                phone = member.Phone,
                email = member.Email,
                expiredAt = member.ExpiredAt,
                memberStatus = member.MemberStatus,
                memberTypeName = memberType?.TypeName,
                maxActiveLoans = eligibility.MaxActiveLoans,
                activeCount = eligibility.CurrentActiveLoans,
                maxAllowed = eligibility.AllowedLoanCount,
                loanPeriodDays = eligibility.LoanPeriodDays,
                allowDuplicateBook = memberType?.AllowDuplicateBook ?? false
            });
        }

        [HttpGet("SearchAvailableBooks")]
        public async Task<IActionResult> SearchAvailableBooks(string? keyword)
        {
            var copies = await _loanRepo.SearchAvailableCopiesAsync(keyword, 20);
            return Json(copies);
        }

        [HttpGet("CheckBarcode/{code}")]
        public async Task<IActionResult> CheckBarcode(string code)
        {
            var copy = await _bookCopyRepo.GetByBarcodeAsync(code);
            if (copy == null)
                return Json(new { valid = false, copy = (object?)null, error = "Không tìm thấy mã vạch bản sao." });
            if (copy.CopyStatus != DatabaseConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE)
                return Json(new { valid = false, copy = (object?)copy, error = $"Bản sao đang ở trạng thái {copy.CopyStatus}." });
            if (copy.CopyCondition == DatabaseConstant.BOOKCOPIES_COPYCONDITION_DAMAGED)
                return Json(new { valid = false, copy = (object?)copy, error = "Bản sao đang hư hỏng nặng." });

            var available = await _loanRepo.SearchAvailableCopiesAsync(copy.Barcode, 5);
            var found = available.FirstOrDefault(x => x.BookCopyId == copy.BookCopyId);
            return found == null
                ? Json(new { valid = false, copy = (object?)copy, error = "Bản sao hiện không sẵn sàng để mượn." })
                : Json(new { valid = true, copy = found, error = (string?)null });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View("Error!");
    }
}
