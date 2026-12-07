using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class BookService
{
    private readonly IBookRepository _books;
    private readonly IAuthorRepository _authors;
    private readonly ICategoryRepository _categories;
    private readonly IPublisherRepository _publishers;
    private readonly ILanguageRepository _languages;
    private readonly IWebHostEnvironment _environment;

    private const int MaxCoverSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public BookService(
        IBookRepository books,
        IAuthorRepository authors,
        ICategoryRepository categories,
        IPublisherRepository publishers,
        ILanguageRepository languages,
        IWebHostEnvironment environment)
    {
        _books = books;
        _authors = authors;
        _categories = categories;
        _publishers = publishers;
        _languages = languages;
        _environment = environment;
    }

    public Task<(IList<BookListDto> Items, int TotalCount)> SearchAsync(BookSearchFilter filter)
        => _books.SearchAsync(filter);

    public async Task<BookDetailDto> GetRequiredAsync(int id)
        => await _books.GetDetailAsync(id) ?? throw new BusinessException("Không tìm thấy đầu sách.");

    public async Task<int> AddAsync(BookEditDto dto)
    {
        await ValidateAsync(dto, 0);
        var path = await SaveCoverAsync(dto.CoverImageFile, dto.Title);

        try
        {
            return await _books.AddAsync(ToEntity(dto, path), dto.SelectedAuthorIds, dto.SelectedCategoryIds);
        }
        catch
        {
            DeleteCover(path);
            throw;
        }
    }

    public async Task<bool> UpdateAsync(BookEditDto dto)
    {
        if (dto.BookId <= 0)
            throw new BusinessException("Không tìm thấy đầu sách.");

        var current = await _books.GetByIdAsync(dto.BookId)
            ?? throw new BusinessException("Không tìm thấy đầu sách.");

        await ValidateAsync(dto, dto.BookId);

        var newPath = dto.CoverImageFile is null
            ? current.CoverImagePath
            : await SaveCoverAsync(dto.CoverImageFile, dto.Title);

        bool result;
        try
        {
            result = await _books.UpdateAsync(ToEntity(dto, newPath), dto.SelectedAuthorIds, dto.SelectedCategoryIds);
        }
        catch
        {
            if (newPath != current.CoverImagePath)
                DeleteCover(newPath);

            throw;
        }

        if (!result)
        {
            if (newPath != current.CoverImagePath)
                DeleteCover(newPath);

            throw new BusinessException("Không thể cập nhật đầu sách.");
        }

        if (newPath != current.CoverImagePath)
            DeleteCover(current.CoverImagePath);

        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        if (id <= 0 || await _books.GetByIdAsync(id) is null)
            throw new BusinessException("Không tìm thấy đầu sách.");

        if (await _books.HasOnLoanCopiesAsync(id))
            throw new BusinessException("Không thể ẩn đầu sách khi còn bản sao đang được mượn.");

        return await _books.SoftDeleteAsync(id);
    }

    public async Task<bool> RestoreAsync(int id)
    {
        if (id <= 0)
            throw new BusinessException("Không tìm thấy đầu sách.");

        var book = await _books.GetByIdAsync(id)
            ?? throw new BusinessException("Không tìm thấy đầu sách.");

        if (book.IsActive)
            return true;

        if (!string.IsNullOrWhiteSpace(book.ISBN) && await _books.IsIsbnDuplicatedAsync(book.ISBN, id))
            throw new BusinessException("ISBN của đầu sách đã bị trùng với một đầu sách khác trong hệ thống.");

        return await _books.RestoreAsync(id);
    }

    public async Task<(int DeletedCount, int BlockedCount)> DeletePermanentAsync(IEnumerable<int> bookIds)
    {
        var ids = (bookIds ?? []).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0)
            throw new BusinessException("Vui lòng chọn ít nhất một đầu sách để xóa.");

        var (deletedCount, blockedCount, coverPaths) = await _books.DeletePermanentBatchAsync(ids);

        // Chỉ xóa file ảnh bìa vật lý sau khi DB transaction đã commit thành công
        foreach (var path in coverPaths)
        {
            DeleteCover(path);
        }

        return (deletedCount, blockedCount);
    }

    private async Task ValidateAsync(BookEditDto dto, int excludeId)
    {
        ArgumentNullException.ThrowIfNull(dto);

        dto.Title = dto.Title?.Trim() ?? string.Empty;
        if (dto.Title.Length == 0)
            throw new BusinessException("Vui lòng nhập nhan đề sách.", nameof(dto.Title));
        if (dto.Title.Length > 255)
            throw new BusinessException("Nhan đề tối đa 255 ký tự.", nameof(dto.Title));

        dto.ISBN = dto.ISBN?.Trim();
        if (string.IsNullOrWhiteSpace(dto.ISBN))
            dto.ISBN = null;
        if (dto.ISBN?.Length > 20)
            throw new BusinessException("ISBN tối đa 20 ký tự.", nameof(dto.ISBN));
        if (dto.ISBN is not null && await _books.IsIsbnDuplicatedAsync(dto.ISBN, excludeId))
            throw new BusinessException("ISBN đã tồn tại trong hệ thống.", nameof(dto.ISBN));

        var isCreate = excludeId == 0;
        var authorsList = dto.SelectedAuthorIds ?? [];
        var categoriesList = dto.SelectedCategoryIds ?? [];

        if (!isCreate && authorsList.Count == 0)
            throw new BusinessException("Vui lòng chọn ít nhất một tác giả.", nameof(dto.SelectedAuthorIds));
        if (!isCreate && categoriesList.Count == 0)
            throw new BusinessException("Vui lòng chọn ít nhất một thể loại.", nameof(dto.SelectedCategoryIds));

        if (authorsList.Count > 0)
        {
            var validAuthorIds = (await _authors.ListAsync())
                .Where(x => x.IsActive)
                .Select(x => x.AuthorId)
                .ToHashSet();

            await ValidateIds(authorsList, validAuthorIds, nameof(dto.SelectedAuthorIds), "tác giả");
        }

        if (categoriesList.Count > 0)
        {
            var validCategoryIds = (await _categories.ListAsync())
                .Where(x => x.IsActive)
                .Select(x => x.CategoryId)
                .ToHashSet();

            await ValidateIds(categoriesList, validCategoryIds, nameof(dto.SelectedCategoryIds), "thể loại");
        }

        if (dto.PublisherId.HasValue && (await _publishers.GetAsync(dto.PublisherId.Value))?.IsActive != true)
            throw new BusinessException("Nhà xuất bản không hợp lệ.", nameof(dto.PublisherId));

        if (dto.LanguageId.HasValue && (await _languages.GetAsync(dto.LanguageId.Value))?.IsActive != true)
            throw new BusinessException("Ngôn ngữ không hợp lệ.", nameof(dto.LanguageId));

        if (dto.PublicationYear.HasValue && (dto.PublicationYear < 1000 || dto.PublicationYear > 9999))
            throw new BusinessException("Năm xuất bản phải từ 1000 đến 9999.", nameof(dto.PublicationYear));

        if (dto.PageCount <= 0)
            throw new BusinessException("Số trang phải lớn hơn 0.", nameof(dto.PageCount));

        if (dto.Subtitle?.Length > 255)
            throw new BusinessException("Nhan đề phụ tối đa 255 ký tự.", nameof(dto.Subtitle));

        if (dto.Edition?.Length > 50)
            throw new BusinessException("Lần xuất bản tối đa 50 ký tự.", nameof(dto.Edition));

        ValidateCover(dto.CoverImageFile);
    }

    private static Task ValidateIds(List<int> ids, HashSet<int> valid, string field, string label)
    {
        if (ids.Any(x => x <= 0) || ids.Distinct().Count() != ids.Count || ids.Any(x => !valid.Contains(x)))
            throw new BusinessException($"Danh sách {label} không hợp lệ hoặc đã ngừng hoạt động.", field);

        return Task.CompletedTask;
    }

    private static Book ToEntity(BookEditDto d, string? cover) => new()
    {
        BookId = d.BookId,
        Title = d.Title.Trim(),
        ISBN = d.ISBN,
        Subtitle = d.Subtitle?.Trim(),
        PublisherId = d.PublisherId,
        LanguageId = d.LanguageId,
        PublicationYear = d.PublicationYear,
        Edition = d.Edition?.Trim(),
        Description = d.Description?.Trim(),
        PageCount = d.PageCount,
        CoverImagePath = cover,
        IsActive = true
    };

    private static void ValidateCover(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return;

        if (file.Length > MaxCoverSize)
            throw new BusinessException("Ảnh bìa tối đa 5 MB.", nameof(BookEditDto.CoverImageFile));

        if (!ImageExtensions.Contains(Path.GetExtension(file.FileName)))
            throw new BusinessException("Ảnh bìa chỉ nhận JPG, PNG hoặc WebP.", nameof(BookEditDto.CoverImageFile));
    }

    private async Task<string?> SaveCoverAsync(IFormFile? file, string bookTitle)
    {
        ValidateCover(file);
        if (file is null || file.Length == 0)
            return null;

        var folder = Path.Combine(_environment.WebRootPath, "uploads", "books");
        Directory.CreateDirectory(folder);

        var slug = CreateFileSlug(bookTitle);
        string name;
        string fullPath;

        do
        {
            var token = Guid.NewGuid().ToString("N")[..8];
            name = $"{slug}-{token}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
            fullPath = Path.Combine(folder, name);
        } while (File.Exists(fullPath));

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream);

        return $"/uploads/books/{name}";
    }

    private static string CreateFileSlug(string value)
    {
        var normalized = (value ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Replace('đ', 'd')
            .Normalize(NormalizationForm.FormD);

        var slug = new StringBuilder(60);
        var separatorPending = false;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (character is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                if (separatorPending && slug.Length > 0 && slug.Length < 60)
                    slug.Append('-');

                separatorPending = false;

                if (slug.Length < 60)
                    slug.Append(character);
            }
            else
            {
                separatorPending = true;
            }

            if (slug.Length >= 60)
                break;
        }

        var result = slug.ToString().Trim('-');
        return string.IsNullOrEmpty(result) ? "book" : result;
    }

    private void DeleteCover(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("/uploads/books/", StringComparison.Ordinal))
            return;

        var file = Path.GetFullPath(Path.Combine(
            _environment.WebRootPath,
            path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)
        ));

        var root = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "uploads", "books"))
            + Path.DirectorySeparatorChar;

        if (file.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(file))
            File.Delete(file);
    }
}