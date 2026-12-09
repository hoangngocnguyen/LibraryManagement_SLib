using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class AcquisitionBatchService(
    IAcquisitionBatchRepository batches,
    IBookRepository books,
    ILocationRepository locations,
    SystemSettingService settings)
{
    public const int MinQuantityPerItem = 1;

    public Task<IList<AcquisitionBatchDto>> GetByBookIdAsync(int bookId)
        => batches.GetByBookIdAsync(bookId);

    public Task<IList<AcquisitionBatchDto>> GetByBatchIdAsync(int batchId)
        => batches.GetByBatchIdAsync(batchId);

    public async Task<PagedResult<AcquisitionListDto>> SearchAsync(AcquisitionSearchFilter filter)
    {
        filter ??= new AcquisitionSearchFilter();
        filter.PageIndex = Math.Max(1, filter.PageIndex);
        filter.PageSize = filter.PageSize is 10 or 20 or 50 ? filter.PageSize : 10;

        if (filter.FromDate.HasValue && filter.ToDate.HasValue && filter.FromDate.Value.Date > filter.ToDate.Value.Date)
            throw new BusinessException("Từ ngày không được lớn hơn đến ngày.", nameof(filter.FromDate));

        var (items, totalCount) = await batches.SearchAsync(filter);
        return new PagedResult<AcquisitionListDto>
        {
            Items = items.ToList(),
            TotalCount = totalCount,
            PageIndex = filter.PageIndex,
            PageSize = filter.PageSize
        };
    }

    public async Task<AcquisitionDetailDto> GetDetailRequiredAsync(int batchId)
    {
        if (batchId <= 0)
            throw new BusinessException("Mã phiếu nhập không hợp lệ.");

        return await batches.GetDetailByIdAsync(batchId)
            ?? throw new BusinessException("Không tìm thấy phiếu nhập sách.");
    }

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

    public async Task<(int BatchId, string BatchCode, IList<int> CopyIds)> CreateAsync(CreateAcquisitionBatchDto dto)
    {
        if (dto is null) throw new BusinessException("Thiếu thông tin phiếu nhập.");
        if (dto.AcquisitionDate.Date > DateTime.Today)
            throw new BusinessException("Ngày nhập không được ở tương lai.", nameof(dto.AcquisitionDate));
        var items = dto.Items ?? [];
        if (items.Count == 0) throw new BusinessException("Phiếu nhập cần ít nhất một đầu sách.", nameof(dto.Items));
        var maxItems = await settings.GetIntAsync("Acquisition.MaxItemsPerBatch", 100);
        var maxQuantity = await settings.GetIntAsync("Acquisition.MaxQuantityPerItem", 2000);
        if (items.Count > maxItems)
            throw new BusinessException($"Mỗi phiếu nhập tối đa {maxItems} đầu sách.", nameof(dto.Items));
        if (items.GroupBy(x => x.BookId).Any(g => g.Count() > 1))
            throw new BusinessException("Mỗi đầu sách chỉ được xuất hiện một lần trên cùng phiếu nhập.", nameof(dto.Items));

        var lines = new List<(AcquisitionBatchItem Item, IList<BookCopy> Copies)>();

        foreach (var item in items)
        {
            if (item.BookId <= 0 || await books.GetByIdAsync(item.BookId) is not { IsActive: true })
                throw new BusinessException("Một đầu sách đã chọn không còn hoạt động.", nameof(item.BookId));
            if (item.Quantity < MinQuantityPerItem || item.Quantity > maxQuantity)
                throw new BusinessException($"Số lượng mỗi đầu sách phải từ 1 đến {maxQuantity:N0}.", nameof(item.Quantity));
            if (item.UnitPrice < 0)
                throw new BusinessException("Đơn giá không được âm.", nameof(item.UnitPrice));
            if (item.LocationId.HasValue && (await locations.GetAsync(item.LocationId.Value))?.IsActive != true)
                throw new BusinessException("Vị trí lưu trữ không hợp lệ.", nameof(item.LocationId));
            if (item.CopyCondition is not ("New" or "Good" or "Fair" or "Damaged"))
                throw new BusinessException("Tình trạng bản sao không hợp lệ.", nameof(item.CopyCondition));

            var rows = new List<BookCopy>(item.Quantity);
            for (var i = 0; i < item.Quantity; i++)
            {
                rows.Add(new BookCopy
                {
                    BookId = item.BookId, LocationId = item.LocationId,
                    AcquisitionDate = dto.AcquisitionDate.Date, AcquisitionPrice = item.UnitPrice,
                    CopyCondition = item.CopyCondition, CopyStatus = "Available", IsActive = true,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
                });
            }
            lines.Add((new AcquisitionBatchItem { BookId = item.BookId, Quantity = item.Quantity, UnitPrice = item.UnitPrice }, rows));
        }

        return await batches.CreateInvoiceAsync(new AcquisitionBatch
        {
            AcquisitionDate = dto.AcquisitionDate.Date,
            SupplierName = string.IsNullOrWhiteSpace(dto.SupplierName) ? null : dto.SupplierName.Trim(),
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            EmployeeId = dto.EmployeeId > 0 ? dto.EmployeeId : null
        }, lines);
    }
}
