namespace SLib23T1080015.Models.DTOs
{
    public class LoanSearchFilter
    {
        public string? SearchKeyword { get; set; } // Mã phiếu, mã thẻ, tên độc giả, tên sách, ISBN
        public string? LoanStatus { get; set; }    // Active, Completed, All
        public bool? OnlyOverdue { get; set; }     // Chỉ lấy phiếu có sách quá hạn
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    /// <summary>
    /// DTO lịch sử lượt trả sách gần nhất (cho màn hình Returns/Index)
    /// </summary>
    public class RecentReturnDto
    {
        public int LoanItemId { get; set; }
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime ReturnedAt { get; set; }
        public string ItemStatus { get; set; } = string.Empty; // Returned hoặc Lost
        public string? ReturnCondition { get; set; }
        public string? Notes { get; set; }
        public bool WasOverdue => ReturnedAt.Date > DueAt.Date;
        public int OverdueDays => WasOverdue ? (ReturnedAt.Date - DueAt.Date).Days : 0;
    }

    /// <summary>
    /// DTO tra cứu bản sao sách khả dụng để chọn mượn
    /// </summary>
    public class AvailableBookCopyDto
    {
        public int BookCopyId { get; set; }
        public int BookId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? ISBN { get; set; }
        public string? AuthorsSummary { get; set; }
        public string? CoverImagePath { get; set; }
        public string? LocationName { get; set; }
        public string CopyCondition { get; set; } = string.Empty;
    }
}
