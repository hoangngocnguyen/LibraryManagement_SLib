using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IBookRepository
{
    Task<(IList<BookListDto> Items, int TotalCount)> SearchAsync(BookSearchFilter filter);
    Task<BookDetailDto?> GetDetailAsync(int bookId);
    Task<Book?> GetByIdAsync(int bookId);
    Task<int> AddAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds);
    Task<bool> UpdateAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds);
    Task<bool> SoftDeleteAsync(int bookId);
    Task<bool> RestoreAsync(int bookId);
    Task<bool> HasOnLoanCopiesAsync(int bookId);
    Task<bool> IsIsbnDuplicatedAsync(string isbn, int excludeBookId);
    Task<(int DeletedCount, int BlockedCount, IList<string> CoverPaths)> DeletePermanentBatchAsync(IEnumerable<int> bookIds);
}
