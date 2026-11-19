using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IBookCopyRepository
{
    Task<IList<BookCopyItemDto>> GetByBookIdAsync(int bookId);
    Task<BookCopy?> GetByIdAsync(int bookCopyId);
    Task<BookCopyItemDto?> GetByBarcodeAsync(string barcode);
    Task<int> AddAsync(BookCopy copy);
    Task<int> AddBatchAsync(IEnumerable<BookCopy> copies);
    Task<bool> UpdateAsync(BookCopy copy);
    Task<bool> UpdateStatusAsync(int bookCopyId, string status, string? condition = null);
    Task<bool> DeleteAsync(int bookCopyId);
    Task<bool> IsInUseAsync(int bookCopyId);
    Task<bool> IsBarcodeDuplicatedAsync(string barcode, int excludeId);
    Task<bool> IsOnLoanAsync(int bookCopyId);
}
