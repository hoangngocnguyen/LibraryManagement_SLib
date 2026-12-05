using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IAcquisitionBatchRepository
{
    Task<IList<AcquisitionBatchDto>> GetByBookIdAsync(int bookId);
    Task<AcquisitionBatchDto?> GetByIdAsync(int batchId, int bookId);
    Task<IList<int>> CreateWithCopiesAsync(AcquisitionBatch batch, IEnumerable<BookCopy> copies);
    Task<bool> UpdateAndSyncCopiesAsync(UpdateAcquisitionBatchDto dto);
}
