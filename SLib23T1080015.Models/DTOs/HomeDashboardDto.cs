namespace SLib23T1080015.Models.DTOs;

public class HomeDashboardDto
{
    public int ActiveLoanCount { get; set; }
    public int OverdueItemCount { get; set; }
    public int AvailableCopyCount { get; set; }
    public int ReturnedTodayCount { get; set; }
    public int DueSoonItemCount { get; set; }
    public IList<HomeDashboardLoanItemDto> OverdueItems { get; set; } = new List<HomeDashboardLoanItemDto>();
    public IList<HomeDashboardLoanItemDto> DueSoonItems { get; set; } = new List<HomeDashboardLoanItemDto>();
}

public class HomeDashboardLoanItemDto
{
    public int LoanId { get; set; }
    public string LoanCode { get; set; } = string.Empty;
    public string MemberCode { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
}
