using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.BusinessLayer;

public class AcquisitionBatchService(IAcquisitionBatchRepository batches)
{
    public Task<IList<AcquisitionBatchDto>> GetByBookIdAsync(int bookId)
        => batches.GetByBookIdAsync(bookId);

    public async Task<AcquisitionBatchDto> GetRequiredAsync(int batchId, int bookId)
    {
        return await batches.GetByIdAsync(batchId, bookId)
            ?? throw new BusinessException("Không tìm thấy đợt nhập thuộc đầu sách này.");
    }

    public async Task<bool> UpdateAsync(UpdateAcquisitionBatchDto dto)
    {
        if (dto is null || dto.BatchId <= 0 || dto.BookId <= 0)
            throw new BusinessException("Thông tin đợt nhập không hợp lệ.");

        if (dto.AcquisitionDate > DateTime.Today)
            throw new BusinessException("Ngày nhập không được ở tương lai.", nameof(dto.AcquisitionDate));

        if (dto.UnitPrice < 0)
            throw new BusinessException("Đơn giá nhập không được âm.", nameof(dto.UnitPrice));

        dto.SupplierName = string.IsNullOrWhiteSpace(dto.SupplierName) ? null : dto.SupplierName.Trim();
        dto.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        var updated = await batches.UpdateAndSyncCopiesAsync(dto);
        if (!updated)
            throw new BusinessException("Không tìm thấy đợt nhập hoặc đợt nhập không thuộc đầu sách này.");

        return true;
    }
}
