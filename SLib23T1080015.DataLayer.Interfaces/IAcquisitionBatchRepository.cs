using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IAcquisitionBatchRepository
{
    Task<IList<AcquisitionBatchDto>> GetByBookIdAsync(int bookId);
    Task<AcquisitionBatchDto?> GetByIdAsync(int batchId, int bookId);
    Task<IList<int>> CreateWithCopiesAsync(AcquisitionBatch batch, IEnumerable<BookCopy> copies);
    Task<(int BatchId, string BatchCode, IList<int> CopyIds)> CreateInvoiceAsync(AcquisitionBatch batch, IEnumerable<(AcquisitionBatchItem Item, IList<BookCopy> Copies)> lines);
    Task<bool> UpdateAndSyncCopiesAsync(UpdateAcquisitionBatchDto dto);
    Task<IList<AcquisitionBatchDto>> GetByBatchIdAsync(int batchId);
    Task<(IList<AcquisitionListDto> Items, int TotalCount)> SearchAsync(AcquisitionSearchFilter filter);
    Task<AcquisitionDetailDto?> GetDetailByIdAsync(int batchId);
}
