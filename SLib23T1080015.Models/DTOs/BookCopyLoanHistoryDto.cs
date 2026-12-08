namespace SLib23T1080015.Models.DTOs;

public class BookCopyLoanHistoryDto
{
    public int LoanId { get; set; }
    public string LoanCode { get; set; } = string.Empty;
    public string MemberCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public DateTime BorrowedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string ItemStatus { get; set; } = string.Empty;
    public string? ReturnCondition { get; set; }
    public string? Notes { get; set; }
    public bool IsOverdue => ItemStatus == "Borrowed" && DueAt.Date < DateTime.Today;
    public int OverdueDays => IsOverdue ? (DateTime.Today - DueAt.Date).Days : 0;
}
