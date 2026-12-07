namespace SLib23T1080015.Models.DTOs;

public class AcquisitionSearchFilter
{
    public string? SearchKeyword { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? EmployeeId { get; set; }
    public string? SortBy { get; set; } = "newest";
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AcquisitionListDto
{
    public int BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public DateTime AcquisitionDate { get; set; }
    public string? SupplierName { get; set; }
    public string? Notes { get; set; }
    public int BookTitleCount { get; set; }
    public int TotalCopies { get; set; }
    public decimal TotalAmount { get; set; }
    public int? EmployeeId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AcquisitionDetailDto
{
    public int BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public DateTime AcquisitionDate { get; set; }
    public string? SupplierName { get; set; }
    public string? Notes { get; set; }
    public int? EmployeeId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int BookTitleCount => Items.Count;
    public int TotalCopies => Items.Sum(x => x.Quantity);
    public decimal TotalAmount => Items.Sum(x => x.LineTotal);
    public List<AcquisitionDetailItemDto> Items { get; set; } = new();
}

public class AcquisitionDetailItemDto
{
    public int BatchItemId { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string? ISBN { get; set; }
    public string? CoverImagePath { get; set; }
    public int Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal LineTotal => Quantity * (UnitPrice ?? 0m);
    public List<AcquisitionCopyCodeDto> Copies { get; set; } = new();
}

public class AcquisitionCopyCodeDto
{
    public int BookCopyId { get; set; }
    public int BatchItemId { get; set; }
    public int BookId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string? LocationName { get; set; }
    public string CopyCondition { get; set; } = string.Empty;
    public string CopyStatus { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
