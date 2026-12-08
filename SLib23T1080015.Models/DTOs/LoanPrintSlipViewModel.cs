namespace SLib23T1080015.Models.DTOs;

public class LoanPrintSlipViewModel
{
    public LoanDetailDto Loan { get; set; } = new();
    public string LibraryName { get; set; } = "THƯ VIỆN SLIB";
    public string? LibraryAddress { get; set; }
    public string? LibraryPhone { get; set; }
}
