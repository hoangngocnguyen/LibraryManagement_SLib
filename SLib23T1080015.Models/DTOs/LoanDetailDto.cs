using SLib23T1080015.Models.Constants;

namespace SLib23T1080015.Models.DTOs
{
    public class LoanListDto
    {
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string? MemberPhone { get; set; }
        public DateTime BorrowedAt { get; set; }
        public string LoanStatus { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int BorrowedItemsCount { get; set; }
        public bool HasOverdue { get; set; }
    }

    public class LoanItemDetailDto
    {
        public int LoanItemId { get; set; }
        public int BookCopyId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string? PrimaryAuthor { get; set; }
        public string? CoverImagePath { get; set; }
        public string? CopyCondition { get; set; }
        public string? BorrowCondition { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
        public string? ReturnCondition { get; set; }
        public string? Notes { get; set; }
        public int RenewalCount { get; set; }
        public int MaxRenewals { get; set; }
        public int RenewalDays { get; set; }
        public bool CanRenew { get; set; }
        public string? RenewalDisabledReason { get; set; }
        public List<LoanRenewalHistoryDto> RenewalHistory { get; set; } = new();
        public bool IsOverdue => ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED && DueAt.Date < DateTime.Today;
        public int OverdueDays => IsOverdue ? (DateTime.Today - DueAt.Date).Days : 0;
    }

    public class LoanRenewalHistoryDto
    {
        public int LoanItemId { get; set; }
        public DateTime RenewedAt { get; set; }
        public DateTime PreviousDueAt { get; set; }
        public DateTime NewDueAt { get; set; }
        public string? EmployeeName { get; set; }
    }

    public class ActiveReturnItemDto
    {
        public int LoanItemId { get; set; }
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string? CopyCondition { get; set; }
        public string? BorrowCondition { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public int RenewalCount { get; set; }
        public int MaxRenewals { get; set; }
        public int RenewalDays { get; set; }
        public bool CanRenew { get; set; }
        public string? RenewalDisabledReason { get; set; }
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public bool IsOverdue => DueAt.Date < DateTime.Today;
        public int OverdueDays => IsOverdue ? (DateTime.Today - DueAt.Date).Days : 0;
    }

    public class LoanDetailDto : LoanListDto
    {
        public string? MemberEmail { get; set; }
        public string? MemberTypeName { get; set; }
        public string? Notes { get; set; }
        public string? EmployeeName { get; set; }
        public List<LoanItemDetailDto> Items { get; set; } = new();
    }
}
