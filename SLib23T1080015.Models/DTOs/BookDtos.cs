using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SLib23T1080015.Models.DTOs;

public class BookEditDto
{
    public int BookId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập nhan đề sách.")]
    [StringLength(255, ErrorMessage = "Nhan đề tối đa 255 ký tự.")]
    public string Title { get; set; } = string.Empty;
    [StringLength(255)] public string? Subtitle { get; set; }
    [StringLength(20)] public string? ISBN { get; set; }
    public int? PublisherId { get; set; }
    public int? LanguageId { get; set; }
    [Range(1000, 9999, ErrorMessage = "Năm xuất bản phải từ 1000 đến 9999.")]
    public short? PublicationYear { get; set; }
    [StringLength(50)] public string? Edition { get; set; }
    public string? Description { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Số trang phải lớn hơn 0.")]
    public int? PageCount { get; set; }
    public string? CoverImagePath { get; set; }
    public List<int> SelectedAuthorIds { get; set; } = new();
    public List<int> SelectedCategoryIds { get; set; } = new();
    public IFormFile? CoverImageFile { get; set; }
}

public class BookListDto
{
    public int BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? ISBN { get; set; }
    public string? PublisherName { get; set; }
    public string? LanguageName { get; set; }
    public short? PublicationYear { get; set; }
    public string? CoverImagePath { get; set; }
    public string AuthorsSummary { get; set; } = string.Empty;
    public string CategoriesSummary { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public bool IsActive { get; set; }
    /// <summary>Đầu sách có đủ điều kiện xóa vĩnh viễn không (chưa từng mượn/trả, không có bản sao đang mượn/đặt trước)</summary>
    public bool CanDeletePermanently { get; set; }
}

public class BookDetailDto : BookListDto
{
    public string? Subtitle { get; set; }
    public string? Edition { get; set; }
    public string? Description { get; set; }
    public int? PageCount { get; set; }
    public int? PublisherId { get; set; }
    public int? LanguageId { get; set; }
    public List<int> AuthorIds { get; set; } = new();
    public List<int> CategoryIds { get; set; } = new();
    public List<BookCopyItemDto> Copies { get; set; } = new();
    public List<AcquisitionBatchDto> Batches { get; set; } = new();
}

public class BookCopyItemDto
{
    public int BookCopyId { get; set; }
    public int BookId { get; set; }
    public int? BatchId { get; set; }
    public string? BatchCode { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public int? LocationId { get; set; }
    public string? LocationName { get; set; }
    public DateTime? AcquisitionDate { get; set; }
    public decimal? AcquisitionPrice { get; set; }
    public string CopyCondition { get; set; } = string.Empty;
    public string CopyStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class BookSearchFilter
{
    public string? SearchKeyword { get; set; }
    public List<int> CategoryIds { get; set; } = new();
    public List<int> AuthorIds { get; set; } = new();
    public List<int> PublisherIds { get; set; } = new();
    public List<int> LanguageIds { get; set; } = new();
    public bool? OnlyAvailable { get; set; }
    /// <summary>Lọc tình trạng kho: null/rỗng = tất cả, "available" = còn bản sao khả dụng, "out_of_stock" = hết bản sao khả dụng</summary>
    public string? StockStatus { get; set; }
    /// <summary>Bao gồm các đầu sách đã ẩn (IsActive = 0) để khôi phục</summary>
    public bool IncludeInactive { get; set; }
    /// <summary>Tiêu chí sắp xếp: newest (mặc định), title_asc, title_desc, available_desc, available_asc, year_desc, year_asc</summary>
    public string? SortBy { get; set; } = "newest";
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AddBookCopiesDto
{
    [Range(1, 500, ErrorMessage = "Số lượng bản sao phải từ 1 đến 500.")]
    public int Quantity { get; set; } = 1;
    public int? LocationId { get; set; }
    public DateTime? AcquisitionDate { get; set; } = DateTime.Today;
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá nhập không được âm.")]
    public decimal? AcquisitionPrice { get; set; }
    [StringLength(200)]
    public string? SupplierName { get; set; }
    public string CopyCondition { get; set; } = "Good";
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class AcquisitionBatchItemInputDto
{
    public int BookId { get; set; }
    public int Quantity { get; set; } = 1;
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Đơn giá không được âm.")]
    public decimal? UnitPrice { get; set; }
    public int? LocationId { get; set; }
    public string CopyCondition { get; set; } = "Good";
}

public class CreateAcquisitionBatchDto
{
    public DateTime AcquisitionDate { get; set; } = DateTime.Today;
    [StringLength(200)] public string? SupplierName { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
    public int? EmployeeId { get; set; }
    public List<AcquisitionBatchItemInputDto> Items { get; set; } = new();
}

public class AcquisitionBatchPageViewModel : CreateAcquisitionBatchDto
{
    public int MaxQuantityPerItem { get; set; } = 2000;
    public int MaxItemsPerBatch { get; set; } = 100;
    public string? BatchCode { get; set; }
    public List<BookListDto> Books { get; set; } = new();
    public List<SLib23T1080015.Models.Entities.Location> Locations { get; set; } = new();
    public int? PrefillBookId { get; set; }
    public string? ReturnUrl { get; set; }
    public int? ReturnBookId { get; set; }
}

public class QuickCreateBookDto
{
    [Required(ErrorMessage = "Vui lòng nhập nhan đề sách.")]
    [StringLength(255)] public string Title { get; set; } = string.Empty;
    [StringLength(20)] public string? ISBN { get; set; }
    public int? PublisherId { get; set; }
    public int? LanguageId { get; set; }
    [Range(1000, 9999)] public short? PublicationYear { get; set; }
}

public class UpdateBookCopyDto
{
    public int BookId { get; set; }
    public int BookCopyId { get; set; }
    public int? LocationId { get; set; }
    public string CopyCondition { get; set; } = "Good";
    public string CopyStatus { get; set; } = "Available";
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class BulkMoveLocationDto
{
    public int BookId { get; set; }
    public List<int> CopyIds { get; set; } = new();
    public int? LocationId { get; set; }
}

public class BulkUpdateCopyStateDto
{
    public int BookId { get; set; }
    public List<int> CopyIds { get; set; } = new();
    public string? CopyCondition { get; set; }
    public string? CopyStatus { get; set; }
}

public class BulkDeleteCopiesDto
{
    public int BookId { get; set; }
    public List<int> CopyIds { get; set; } = new();
}

public class PrintLabelsViewModel
{
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string? ISBN { get; set; }
    public IList<BookCopyItemDto> Copies { get; set; } = new List<BookCopyItemDto>();
    public IList<PrintLabelGroupViewModel> Groups { get; set; } = new List<PrintLabelGroupViewModel>();
}

public class PrintLabelGroupViewModel
{
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public IList<BookCopyItemDto> Copies { get; set; } = new List<BookCopyItemDto>();
}

public class AcquisitionBatchDto
{
    public int BatchId { get; set; }
    public int BookId { get; set; }
    public int BatchItemId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public DateTime AcquisitionDate { get; set; }
    public decimal? UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? SupplierName { get; set; }
    public string? Notes { get; set; }
    public int ActiveCopyCount { get; set; }
}

public class UpdateAcquisitionBatchDto
{
    public int BatchId { get; set; }
    public int BookId { get; set; }
    public DateTime AcquisitionDate { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Đơn giá nhập không được âm.")]
    public decimal? UnitPrice { get; set; }
    [StringLength(200)]
    public string? SupplierName { get; set; }
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class ReceiptPrintItemViewModel
{
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int CopyCount { get; set; }
}

public class ReceiptPrintViewModel
{
    public int BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public List<ReceiptPrintItemViewModel> Items { get; set; } = new();
    public string? ReturnUrl { get; set; }
    public int? ReturnBookId { get; set; }
}
