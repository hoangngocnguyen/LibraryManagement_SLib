using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class BookCopyService(IBookCopyRepository copies, IBookRepository books, ILocationRepository locations)
{
    private static readonly HashSet<string> Conditions = new(StringComparer.OrdinalIgnoreCase) { "New", "Good", "Fair", "Damaged" };
    private static readonly HashSet<string> Statuses = new(StringComparer.OrdinalIgnoreCase) { "Available", "OnLoan", "Reserved", "Lost", "Withdrawn" };

    public async Task<int> AddBatchAsync(int bookId,AddBookCopiesDto dto)
    {
        if(dto is null) throw new BusinessException("Thiếu thông tin nhập bản sao.");
        if(await books.GetByIdAsync(bookId) is not { IsActive:true }) throw new BusinessException("Không tìm thấy đầu sách hoặc đầu sách đã ẩn.");
        if(dto.Quantity is <1 or >500) throw new BusinessException("Số lượng bản sao phải từ 1 đến 500.",nameof(dto.Quantity));
        if(!Conditions.Contains(dto.CopyCondition)) throw new BusinessException("Tình trạng bản sao không hợp lệ.",nameof(dto.CopyCondition));
        if(dto.AcquisitionDate>DateTime.Today) throw new BusinessException("Ngày nhập kho không được ở tương lai.",nameof(dto.AcquisitionDate));
        if(dto.AcquisitionPrice<0) throw new BusinessException("Giá nhập không được âm.",nameof(dto.AcquisitionPrice));
        if(dto.LocationId.HasValue && (await locations.GetAsync(dto.LocationId.Value))?.IsActive!=true) throw new BusinessException("Vị trí lưu trữ không hợp lệ.",nameof(dto.LocationId));
        var provided=dto.Barcodes.Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>x.Trim()).ToList();
        if(!string.IsNullOrWhiteSpace(dto.BarcodeInput)) provided=dto.BarcodeInput.Split(new[]{'\r','\n',',',';'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).ToList();
        if(provided.Count>0 && provided.Count!=dto.Quantity) throw new BusinessException("Số mã vạch phải bằng số lượng bản sao.",nameof(dto.Barcodes));
        var barcodes=new List<string>();
        if(provided.Count>0) barcodes=provided;
        else {
            var sequence=0;
            while(barcodes.Count<dto.Quantity) {
                var candidate=$"BC{bookId:D6}-{++sequence:D3}";
                if(!await copies.IsBarcodeDuplicatedAsync(candidate,0)) barcodes.Add(candidate);
            }
        }
        if(barcodes.Any(x=>x.Length>50) || barcodes.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=barcodes.Count) throw new BusinessException("Mã vạch bị trùng hoặc dài quá 50 ký tự.",nameof(dto.Barcodes));
        foreach(var barcode in barcodes) if(await copies.IsBarcodeDuplicatedAsync(barcode,0)) throw new BusinessException($"Mã vạch {barcode} đã tồn tại.",nameof(dto.Barcodes));
        return await copies.AddBatchAsync(barcodes.Select(barcode=>new BookCopy { BookId=bookId,Barcode=barcode,LocationId=dto.LocationId,AcquisitionDate=dto.AcquisitionDate,AcquisitionPrice=dto.AcquisitionPrice,CopyCondition=dto.CopyCondition,CopyStatus="Available" }));
    }

    public async Task<bool> UpdateAsync(UpdateBookCopyDto dto)
    {
        if(dto is null) throw new BusinessException("Thiếu thông tin cập nhật bản sao.");
        if(dto.BookCopyId<=0) throw new BusinessException("Không tìm thấy bản sao.");
        var copy=await copies.GetByIdAsync(dto.BookCopyId) ?? throw new BusinessException("Không tìm thấy bản sao.");
        if(!Conditions.Contains(dto.CopyCondition)) throw new BusinessException("Tình trạng bản sao không hợp lệ.",nameof(dto.CopyCondition));
        if(!Statuses.Contains(dto.CopyStatus)) throw new BusinessException("Trạng thái bản sao không hợp lệ.",nameof(dto.CopyStatus));
        if(await copies.IsOnLoanAsync(dto.BookCopyId) && dto.CopyStatus!="OnLoan") throw new BusinessException("Bản sao đang được mượn, không thể đổi trạng thái.",nameof(dto.CopyStatus));
        if(dto.LocationId.HasValue && dto.LocationId!=copy.LocationId && (await locations.GetAsync(dto.LocationId.Value))?.IsActive!=true) throw new BusinessException("Vị trí lưu trữ không hợp lệ.",nameof(dto.LocationId));
        copy.LocationId=dto.LocationId; copy.CopyCondition=dto.CopyCondition; copy.CopyStatus=dto.CopyStatus;
        return await copies.UpdateAsync(copy);
    }

    public async Task<bool> DeleteAsync(int bookId,int id)
    {
        var copy=await copies.GetByIdAsync(id) ?? throw new BusinessException("Không tìm thấy bản sao.");
        if(copy.BookId!=bookId) throw new BusinessException("Bản sao không thuộc đầu sách này.");
        if(await copies.IsInUseAsync(id)) throw new BusinessException("Bản sao đã có lịch sử mượn; hãy chuyển trạng thái sang thanh lý.");
        return await copies.DeleteAsync(copy.BookCopyId);
    }
}
