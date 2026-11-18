using System.ComponentModel.DataAnnotations;
using SLib23T1080015.Models.Constants;

namespace SLib23T1080015.Models.DTOs;

public class MemberEditDto
{
    public int MemberId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập mã thẻ độc giả.")][MaxLength(50)] public string MemberCode { get; set; } = string.Empty;
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại độc giả.")] public int MemberTypeId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")][MaxLength(100)] public string FullName { get; set; } = string.Empty;
    [DataType(DataType.Date)] public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")][MaxLength(100)] public string? Email { get; set; }
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")][MaxLength(20)] public string? Phone { get; set; }
    [MaxLength(255)] public string? Address { get; set; }
    [MaxLength(100)] public string? Organization { get; set; }
    [DataType(DataType.Date)] public DateTime? ExpiredAt { get; set; }
    public string MemberStatus { get; set; } = DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE;
    public string? Notes { get; set; }
}

public class MemberListDto
{
    public int MemberId { get; set; }
    public string MemberCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string MemberTypeName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Organization { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime? ExpiredAt { get; set; }
    public string MemberStatus { get; set; } = "";
    public int CurrentBorrowingCount { get; set; }
    public bool IsCardExpired => ExpiredAt.HasValue && ExpiredAt.Value.Date < DateTime.Today;
}

public class MemberLoanHistoryDto
{
    public int LoanId { get; set; }
    public string LoanCode { get; set; } = "";
    public DateTime BorrowedAt { get; set; }
    public string LoanStatus { get; set; } = "";
    public int TotalItems { get; set; }
    public int BorrowedItemsCount { get; set; }
    public string? BookTitles { get; set; }
}

public class MemberDetailDto : MemberListDto
{
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public int MaxActiveLoans { get; set; }
    public int LoanPeriodDays { get; set; }
    public List<MemberLoanHistoryDto> RecentLoans { get; set; } = new();
}

public class MemberSearchFilter
{
    public string? SearchKeyword { get; set; }
    public int? MemberTypeId { get; set; }
    public string? MemberStatus { get; set; }
    public bool? OnlyActive { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class MemberStatusRequest { public int MemberId { get; set; } public string Status { get; set; } = ""; public string? Reason { get; set; } }
public class MemberExtendRequest { public int MemberId { get; set; } public int? Months { get; set; } public DateTime? NewExpiredAt { get; set; } }
