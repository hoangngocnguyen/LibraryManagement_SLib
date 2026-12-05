using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class BookCopyService(
    IBookCopyRepository copies,
    IBookRepository books,
    ILocationRepository locations,
    IAcquisitionBatchRepository batches)
{
    private static readonly HashSet<string> Conditions = new(StringComparer.OrdinalIgnoreCase) { "New", "Good", "Fair", "Damaged" };
    private static readonly HashSet<string> EditableStatuses = new(StringComparer.OrdinalIgnoreCase) { "Available", "Withdrawn" };

    /// <summary>
    /// Nhập lô bản sao mới với mã vạch tự động sinh theo quy tắc YYYY000001.
    /// Trả về danh sách BookCopyId vừa tạo để hỗ trợ in tem nhãn.
    /// </summary>
    public async Task<IList<int>> AddBatchAsync(int bookId, AddBookCopiesDto dto)
    {
        if (dto is null) throw new BusinessException("Thiếu thông tin nhập bản sao.");
        if (await books.GetByIdAsync(bookId) is not { IsActive: true })
            throw new BusinessException("Không tìm thấy đầu sách hoặc đầu sách đã ẩn.");
        if (dto.Quantity is < 1 or > 500)
            throw new BusinessException("Số lượng bản sao phải từ 1 đến 500.", nameof(dto.Quantity));
        if (!Conditions.Contains(dto.CopyCondition))
            throw new BusinessException("Tình trạng bản sao không hợp lệ.", nameof(dto.CopyCondition));
        if (dto.AcquisitionDate > DateTime.Today)
            throw new BusinessException("Ngày nhập kho không được ở tương lai.", nameof(dto.AcquisitionDate));
        if (dto.AcquisitionPrice < 0)
            throw new BusinessException("Giá nhập không được âm.", nameof(dto.AcquisitionPrice));
        if (dto.LocationId.HasValue && (await locations.GetAsync(dto.LocationId.Value))?.IsActive != true)
            throw new BusinessException("Vị trí lưu trữ không hợp lệ.", nameof(dto.LocationId));

        var year = DateTime.Now.Year;
        var nextSeq = await copies.GetNextBarcodeSequenceAsync(year);
        var barcodes = new List<string>(dto.Quantity);

        while (barcodes.Count < dto.Quantity)
        {
            var candidate = $"{year}{nextSeq:D6}";
            nextSeq++;
            if (!await copies.IsBarcodeDuplicatedAsync(candidate, 0))
                barcodes.Add(candidate);
        }

        var acquisitionDate = dto.AcquisitionDate ?? DateTime.Today;
        var notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        var supplierName = string.IsNullOrWhiteSpace(dto.SupplierName) ? null : dto.SupplierName.Trim();

        var batch = new AcquisitionBatch
        {
            BookId = bookId,
            AcquisitionDate = acquisitionDate,
            UnitPrice = dto.AcquisitionPrice,
            Quantity = dto.Quantity,
            SupplierName = supplierName,
            Notes = notes
        };

        var copyRows = barcodes.Select(barcode => new BookCopy
        {
            BookId = bookId,
            Barcode = barcode,
            LocationId = dto.LocationId,
            AcquisitionDate = acquisitionDate,
            AcquisitionPrice = dto.AcquisitionPrice,
            CopyCondition = dto.CopyCondition,
            CopyStatus = "Available",
            Notes = notes,
            IsActive = true
        });

        return await batches.CreateWithCopiesAsync(batch, copyRows);
    }

    /// <summary>
    /// Cập nhật đơn lẻ bản sao (tuân thủ State Machine: khóa OnLoan, Reserved, Lost).
    /// </summary>
    public async Task<bool> UpdateAsync(UpdateBookCopyDto dto)
    {
        if (dto is null) throw new BusinessException("Thiếu thông tin cập nhật bản sao.");
        if (dto.BookId <= 0 || dto.BookCopyId <= 0)
            throw new BusinessException("Thông tin bản sao không hợp lệ.");

        var copy = await copies.GetByIdAsync(dto.BookCopyId)
            ?? throw new BusinessException("Không tìm thấy bản sao.");

        if (copy.BookId != dto.BookId)
            throw new BusinessException("Bản sao không thuộc đầu sách này.");

        if (!Conditions.Contains(dto.CopyCondition))
            throw new BusinessException("Tình trạng bản sao không hợp lệ.", nameof(dto.CopyCondition));

        if (!string.Equals(dto.CopyStatus, copy.CopyStatus, StringComparison.OrdinalIgnoreCase))
        {
            if (!EditableStatuses.Contains(copy.CopyStatus) || !EditableStatuses.Contains(dto.CopyStatus))
                throw new BusinessException("Chỉ được phép chuyển đổi trạng thái giữa Có thể mượn (Available) và Thanh lý (Withdrawn). Các trạng thái Đang mượn/Đã đặt/Mất chỉ thay đổi qua nghiệp vụ Mượn - Trả.", nameof(dto.CopyStatus));
        }

        if (dto.LocationId.HasValue && dto.LocationId != copy.LocationId
            && (await locations.GetAsync(dto.LocationId.Value))?.IsActive != true)
            throw new BusinessException("Vị trí lưu trữ không hợp lệ.", nameof(dto.LocationId));

        copy.LocationId = dto.LocationId;
        copy.CopyCondition = dto.CopyCondition.Trim();
        copy.CopyStatus = EditableStatuses.Contains(dto.CopyStatus)
            ? dto.CopyStatus.Trim()
            : copy.CopyStatus;
        copy.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        if (!await copies.UpdateAsync(copy))
            throw new BusinessException("Không thể cập nhật bản sao. Bản ghi không còn hoạt động hoặc đã bị thay đổi.");

        return true;
    }

    public async Task<bool> BulkUpdateLocationAsync(BulkMoveLocationDto dto)
    {
        if (dto is null || dto.BookId <= 0) throw new BusinessException("Thông tin đầu sách không hợp lệ.");
        var ids = (dto.CopyIds ?? []).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) throw new BusinessException("Vui lòng chọn ít nhất một bản sao.");

        if (dto.LocationId.HasValue && (await locations.GetAsync(dto.LocationId.Value))?.IsActive != true)
            throw new BusinessException("Vị trí lưu trữ không hợp lệ.");

        return await copies.BulkUpdateLocationAsync(dto.BookId, ids, dto.LocationId);
    }

    public async Task<bool> BulkUpdateStateAsync(BulkUpdateCopyStateDto dto)
    {
        if (dto is null || dto.BookId <= 0) throw new BusinessException("Thông tin đầu sách không hợp lệ.");
        var ids = (dto.CopyIds ?? []).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) throw new BusinessException("Vui lòng chọn ít nhất một bản sao.");

        var condition = string.IsNullOrWhiteSpace(dto.CopyCondition) ? null : dto.CopyCondition.Trim();
        var status = string.IsNullOrWhiteSpace(dto.CopyStatus) ? null : dto.CopyStatus.Trim();

        if (condition is null && status is null)
            throw new BusinessException("Vui lòng chọn Tình trạng hoặc Trạng thái cần cập nhật.");

        if (condition is not null && !Conditions.Contains(condition))
            throw new BusinessException("Tình trạng vật lý không hợp lệ.");

        if (status is not null)
        {
            if (!EditableStatuses.Contains(status))
                throw new BusinessException("Chỉ được phép cập nhật trạng thái sang Có thể mượn (Available) hoặc Thanh lý (Withdrawn).");

            var lockedBarcodes = await copies.GetLockedStatusBarcodesAsync(ids);
            if (lockedBarcodes.Count > 0)
                throw new BusinessException($"Không thể đổi trạng thái của các bản sao đang mượn / đặt trước / báo mất: {string.Join(", ", lockedBarcodes)}.");
        }

        return await copies.BulkUpdateStateAsync(dto.BookId, ids, condition, status);
    }

    public async Task<int> BulkSoftDeleteAsync(BulkDeleteCopiesDto dto)
    {
        if (dto is null || dto.BookId <= 0) throw new BusinessException("Thông tin đầu sách không hợp lệ.");
        var ids = (dto.CopyIds ?? []).Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) throw new BusinessException("Vui lòng chọn ít nhất một bản sao.");

        var inUseBarcodes = await copies.GetInUseBarcodesAsync(ids);
        if (inUseBarcodes.Count > 0)
            throw new BusinessException($"Không thể xóa các bản sao đã có lịch sử mượn hoặc đang được mượn ({string.Join(", ", inUseBarcodes)}). Hãy chuyển sang trạng thái Thanh lý.");

        return await copies.SoftDeleteBatchAsync(dto.BookId, ids);
    }

    public async Task<bool> DeleteAsync(int bookId, int id)
    {
        var copy = await copies.GetByIdAsync(id) ?? throw new BusinessException("Không tìm thấy bản sao.");
        if (copy.BookId != bookId) throw new BusinessException("Bản sao không thuộc đầu sách này.");
        if (copy.CopyStatus == "OnLoan" || await copies.IsInUseAsync(id))
            throw new BusinessException("Bản sao đã có lịch sử mượn; hãy chuyển trạng thái sang thanh lý.");
        return await copies.DeleteAsync(copy.BookCopyId);
    }

    public Task<IList<BookCopyItemDto>> GetByIdsAsync(int bookId, IEnumerable<int> copyIds)
        => copies.GetByIdsAsync(bookId, copyIds);

    public async Task<BookCopyItemDto> GetRequiredDetailAsync(int bookId, int id)
    {
        var list = await copies.GetByIdsAsync(bookId, [id]);
        return list.FirstOrDefault() ?? throw new BusinessException("Không tìm thấy bản sao.");
    }
}
