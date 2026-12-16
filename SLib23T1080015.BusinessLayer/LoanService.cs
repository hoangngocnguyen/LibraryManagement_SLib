using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    public class LoanService
    {
        private readonly ILoanRepository _loanRepo;
        private readonly IBookRepository _bookRepo;
        private readonly IMemberRepository _memberRepo;
        private readonly IBookCopyRepository _bookCopyRepo;
        private readonly IMemberTypeRepository _memberTypeRepo;
        private readonly SystemSettingService _settings;

        public LoanService(ILoanRepository loanRepo, IBookRepository bookRepo, IMemberRepository memberRepo,
            IBookCopyRepository bookCopyRepo, IMemberTypeRepository memberTypeRepo, SystemSettingService settings)
        {
            _loanRepo = loanRepo;
            _bookRepo = bookRepo;
            _memberRepo = memberRepo;
            _bookCopyRepo = bookCopyRepo;
            _memberTypeRepo = memberTypeRepo;
            _settings = settings;
        }

        public async Task<LoanEligibilityResult> CheckBorrowEligibilityAsync(int memberId)
        {
            var member = await _memberRepo.GetByIdAsync(memberId);
            if (member == null)
                return new LoanEligibilityResult { Eligible = false, ErrorMessage = "Không tìm thấy bạn đọc." };

            var memberType = await _memberRepo.GetMemberTypeAsync(member.MemberTypeId);
            var current = await _loanRepo.GetActiveLoanItemCountByMemberIdAsync(memberId);
            var result = new LoanEligibilityResult
            {
                MaxActiveLoans = memberType?.MaxActiveLoans ?? 0,
                CurrentActiveLoans = current,
                AllowedLoanCount = Math.Max(0, (memberType?.MaxActiveLoans ?? 0) - current),
                LoanPeriodDays = memberType?.LoanPeriodDays ?? 14
            };

            if (member.MemberStatus != DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE)
                result.ErrorMessage = "Thẻ bạn đọc không ở trạng thái hoạt động.";
            else if (member.ExpiredAt.HasValue && member.ExpiredAt.Value.Date < DateTime.Today)
                result.ErrorMessage = "Thẻ bạn đọc đã hết hạn sử dụng.";
            else if (await _settings.GetBoolAsync("Loan.BlockBorrowWhenOverdue", true) && await _loanRepo.HasOverdueItemsAsync(memberId))
                result.ErrorMessage = "Bạn đọc đang có sách mượn bị quá hạn.";
            else if (result.AllowedLoanCount <= 0)
                result.ErrorMessage = "Bạn đọc đã đạt hạn mức mượn tối đa.";
            else
                result.Eligible = true;

            return result;
        }

        public Task<IList<BookCopyLoanHistoryDto>> GetHistoryByBookCopyIdAsync(int bookCopyId)
            => _loanRepo.GetHistoryByBookCopyIdAsync(bookCopyId);

        public async Task<int> CreateLoanAsync(CreateLoanDto dto)
        {
            var eligibility = await CheckBorrowEligibilityAsync(dto.MemberId);
            if (!eligibility.Eligible)
                throw new InvalidOperationException(eligibility.ErrorMessage ?? "Bạn đọc không đủ điều kiện mượn sách.");

            var copyIds = dto.BookCopyIds?.Distinct().ToList() ?? new List<int>();
            if (copyIds.Count == 0)
                throw new ArgumentException("Vui lòng chọn ít nhất một cuốn sách để mượn.");
            if (copyIds.Count != dto.BookCopyIds!.Count)
                throw new ArgumentException("Không được chọn trùng bản sao sách trong cùng một phiếu mượn.");
            if (copyIds.Count > eligibility.AllowedLoanCount)
                throw new ArgumentException("Vượt quá số lượng sách được phép mượn.");

            var dueAt = DateTime.Today.AddDays(eligibility.LoanPeriodDays);
            var member = await _memberRepo.GetByIdAsync(dto.MemberId)
                ?? throw new InvalidOperationException("Không tìm thấy bạn đọc.");
            var memberType = await _memberTypeRepo.GetAsync(member.MemberTypeId)
                ?? throw new InvalidOperationException("Không tìm thấy loại bạn đọc.");
            var items = new List<LoanItem>();
            var selectedBookIds = new HashSet<int>();
            foreach (var copyId in copyIds)
            {
                var copy = await _bookCopyRepo.GetByIdAsync(copyId);
                if (copy == null)
                    throw new InvalidOperationException($"Không tìm thấy bản sao sách #{copyId}.");
                if (!selectedBookIds.Add(copy.BookId) && !memberType.AllowDuplicateBook)
                    throw new ArgumentException("Không được mượn 2 quyển cùng một đầu sách trong cùng phiếu mượn.");
                if (!memberType.AllowDuplicateBook && await _loanRepo.HasActiveLoanForBookAsync(dto.MemberId, copy.BookId))
                {
                    var book = await _bookRepo.GetByIdAsync(copy.BookId);
                    var bookTitle = string.IsNullOrWhiteSpace(book?.Title) ? $"#{copy.BookId}" : book.Title;
                    throw new InvalidOperationException($"Bạn đọc đang mượn một bản sao của đầu sách '{bookTitle}' và chưa trả.");
                }
                if (copy.CopyStatus != DatabaseConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE)
                    throw new InvalidOperationException($"Bản sao {copy.Barcode} không ở trạng thái sẵn sàng.");
                if (copy.CopyCondition == DatabaseConstant.BOOKCOPIES_COPYCONDITION_DAMAGED)
                    throw new InvalidOperationException($"Bản sao {copy.Barcode} đang hư hỏng nặng, không thể cho mượn.");

                items.Add(new LoanItem
                {
                    BookCopyId = copyId,
                    BorrowCondition = copy.CopyCondition,
                    DueAt = dueAt,
                    ItemStatus = DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED
                });
            }

            var suffix = Random.Shared.Next(1000, 10000).ToString("D4");
            var loan = new Loan
            {
                LoanCode = $"PM-{DateTime.Today:yyyyMMdd}-{suffix}",
                MemberId = dto.MemberId,
                EmployeeId = dto.EmployeeId,
                BorrowedAt = DateTime.Now,
                LoanStatus = DatabaseConstant.LOANS_LOANSTATUS_ACTIVE,
                Notes = dto.Notes
            };

            return await _loanRepo.CreateLoanAsync(loan, items);
        }

        public RenewalEligibilityResult CheckRenewalEligibility(string itemStatus, DateTime dueAt,
            int renewalCount, int maxRenewals, int renewalDays, DateTime today)
        {
            var result = new RenewalEligibilityResult();
            var stateReason = GetRenewalStateReason(itemStatus, dueAt, today);
            if (stateReason != null)
                result.Reason = stateReason;
            else if (renewalCount >= maxRenewals)
                result.Reason = maxRenewals <= 0
                    ? "Loại bạn đọc này không có lượt gia hạn."
                    : $"Đã dùng hết {renewalCount}/{maxRenewals} lượt gia hạn.";
            else if (renewalDays <= 0)
                result.Reason = "Thời gian gia hạn của loại bạn đọc chưa được cấu hình hợp lệ.";
            else
                result.CanRenew = true;

            return result;
        }

        private static string? GetRenewalStateReason(string itemStatus, DateTime dueAt, DateTime today)
        {
            if (itemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED)
                return "Chỉ có thể gia hạn sách đang được mượn.";
            return dueAt.Date < today.Date ? "Sách đã quá hạn trả." : null;
        }

        public async Task<DateTime> RenewItemAsync(int loanItemId, int? employeeId)
        {
            var today = DateTime.Today;
            var item = await _loanRepo.GetItemByIdAsync(loanItemId);
            if (item == null)
                throw new InvalidOperationException("Chỉ có thể gia hạn sách đang được mượn.");
            var stateReason = GetRenewalStateReason(item.ItemStatus, item.DueAt, today);
            if (stateReason != null)
                throw new InvalidOperationException(stateReason);

            var loan = await _loanRepo.GetByIdAsync(item.LoanId)
                ?? throw new InvalidOperationException("Không tìm thấy phiếu mượn.");
            var member = await _memberRepo.GetByIdAsync(loan.MemberId)
                ?? throw new InvalidOperationException("Không tìm thấy bạn đọc.");
            var memberType = await _memberTypeRepo.GetAsync(member.MemberTypeId)
                ?? throw new InvalidOperationException("Không tìm thấy loại bạn đọc.");
            var renewalCount = await _loanRepo.GetRenewalCountAsync(loanItemId);
            var eligibility = CheckRenewalEligibility(item.ItemStatus, item.DueAt, renewalCount,
                memberType.MaxRenewals, memberType.RenewalDays, today);
            if (!eligibility.CanRenew)
                throw new InvalidOperationException(eligibility.Reason ?? "Không thể gia hạn sách.");

            return await _loanRepo.RenewItemAsync(loanItemId, employeeId, memberType.RenewalDays, memberType.MaxRenewals, today)
                ?? throw new InvalidOperationException("Không thể gia hạn. Trạng thái sách đã thay đổi hoặc đã hết lượt gia hạn.");
        }

        public async Task ReturnSingleItemAsync(ReturnBookItemDto dto)
        {
            var item = await _loanRepo.GetItemByIdAsync(dto.LoanItemId);
            if (item == null || item.ItemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED)
                throw new InvalidOperationException("Mục mượn không tồn tại hoặc đã được trả trước đó.");

            var status = dto.ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST
                ? DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST
                : DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED;
            string? condition = null;
            if (status == DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED)
            {
                var copy = await _bookCopyRepo.GetByIdAsync(item.BookCopyId);
                if (copy == null)
                    throw new InvalidOperationException("Không tìm thấy bản sao sách để xác định tình trạng lúc mượn.");

                var currentRank = ReturnConditionRank(copy.CopyCondition);
                var returnRank = ReturnConditionRank(dto.ReturnCondition);
                if (currentRank < 0 || returnRank < 0)
                    throw new InvalidOperationException("Tình trạng bản sao hoặc tình trạng khi trả không hợp lệ.");
                if (returnRank < currentRank)
                    throw new InvalidOperationException($"Tình trạng khi trả không được tốt hơn tình trạng lúc mượn ({DisplayMapper.ToCopyConditionText(copy.CopyCondition)}).");
                condition = dto.ReturnCondition;
            }

            var ok = await _loanRepo.ReturnItemAsync(dto.LoanItemId, DateTime.Now, status, condition, dto.Notes);
            if (!ok) throw new InvalidOperationException("Không thể ghi nhận trả sách.");
        }

        public async Task ReturnMultipleItemsAsync(ReturnMultipleItemsDto dto)
        {
            foreach (var item in dto.Items)
                await ReturnSingleItemAsync(item);
        }

        public async Task<LoanItemDetailDto?> QuickScanBarcodeForReturnAsync(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return null;
            return await _loanRepo.FindActiveItemByBarcodeAsync(barcode.Trim());
        }

        private static int ReturnConditionRank(string? condition) => condition switch
        {
            DatabaseConstant.BOOKCOPIES_COPYCONDITION_NEW => 0,
            DatabaseConstant.BOOKCOPIES_COPYCONDITION_GOOD => 1,
            DatabaseConstant.BOOKCOPIES_COPYCONDITION_FAIR => 2,
            DatabaseConstant.BOOKCOPIES_COPYCONDITION_DAMAGED => 3,
            _ => -1
        };
    }
}
