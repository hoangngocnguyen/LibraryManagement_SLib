using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IBookCopyRepository
{
    Task<IList<BookCopyItemDto>> GetByBookIdAsync(int bookId);
    Task<IList<BookCopyItemDto>> GetByIdsAsync(int bookId, IEnumerable<int> copyIds);
    Task<BookCopy?> GetByIdAsync(int bookCopyId);
    Task<BookCopyItemDto?> GetByBarcodeAsync(string barcode);
    Task<int> GetNextBarcodeSequenceAsync(int year);
    Task<int> AddAsync(BookCopy copy);
    Task<IList<int>> AddBatchAsync(IEnumerable<BookCopy> copies);
    Task<bool> UpdateAsync(BookCopy copy);
    Task<bool> UpdateStatusAsync(int bookCopyId, string status, string? condition = null);
    Task<bool> BulkUpdateLocationAsync(int bookId, IEnumerable<int> copyIds, int? locationId);
    Task<bool> BulkUpdateStateAsync(int bookId, IEnumerable<int> copyIds, string? copyCondition, string? copyStatus);
    Task<bool> DeleteAsync(int bookCopyId);
    Task<int> SoftDeleteBatchAsync(int bookId, IEnumerable<int> copyIds);
    Task<bool> IsInUseAsync(int bookCopyId);
    Task<IList<string>> GetInUseBarcodesAsync(IEnumerable<int> copyIds);
    Task<IList<string>> GetLockedStatusBarcodesAsync(IEnumerable<int> copyIds);
    Task<bool> IsBarcodeDuplicatedAsync(string barcode, int excludeId);
    Task<bool> IsOnLoanAsync(int bookCopyId);
}
