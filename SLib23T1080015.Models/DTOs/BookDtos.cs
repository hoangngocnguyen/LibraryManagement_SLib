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
}

public class BookCopyItemDto
{
    public int BookCopyId { get; set; }
    public int BookId { get; set; }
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
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AddBookCopiesDto
{
    [Range(1, 500, ErrorMessage = "Số lượng bản sao phải từ 1 đến 500.")]
    public int Quantity { get; set; } = 1;
    public int? LocationId { get; set; }
    public DateTime? AcquisitionDate { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá nhập không được âm.")]
    public decimal? AcquisitionPrice { get; set; }
    public string CopyCondition { get; set; } = "Good";
    public List<string> Barcodes { get; set; } = new();
    public string? BarcodeInput { get; set; }
}

public class UpdateBookCopyDto
{
    public int BookCopyId { get; set; }
    public int? LocationId { get; set; }
    public string CopyCondition { get; set; } = "Good";
    public string CopyStatus { get; set; } = "Available";
}
