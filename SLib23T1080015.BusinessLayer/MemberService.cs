using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer;

public class MemberService(IMemberRepository repository, SystemSettingService settings)
{
    public const int MaxRenewMonths = 12;
    public const int MaxCardValidityMonths = 48;

    public async Task<PagedResult<MemberListDto>> SearchAsync(MemberSearchFilter filter)
    {
        filter.PageIndex = Math.Max(1, filter.PageIndex);
        filter.PageSize = Math.Clamp(filter.PageSize, 5, 50);
        var (items,total) = await repository.SearchAsync(filter);
        return new PagedResult<MemberListDto> { Items=items.ToList(), TotalCount=total, PageIndex=filter.PageIndex, PageSize=filter.PageSize };
    }
    public Task<MemberDetailDto?> GetDetailAsync(int id) => repository.GetDetailAsync(id);
    public Task<IList<MemberDetailDto>> GetCardPrintDetailsAsync(IReadOnlyCollection<int> memberIds)
        => repository.GetCardPrintDetailsAsync(memberIds);
    public async Task<Member> GetRequiredAsync(int id) => await repository.GetByIdAsync(id) ?? throw new BusinessException("Không tìm thấy độc giả.");
    public Task<IList<MemberType>> GetActiveTypesAsync() => repository.GetActiveMemberTypesAsync();
    public Task<MemberType?> GetTypeAsync(int id) => repository.GetMemberTypeAsync(id);

    public async Task<int> CreateAsync(MemberEditDto input)
    {
        await ValidateCommon(input, validateCode: false);
        var code=input.MemberCode?.Trim() ?? string.Empty;
        if(code.Length > 30) throw new BusinessException("Mã thẻ tối đa 30 ký tự.",nameof(input.MemberCode));
        if(!string.IsNullOrWhiteSpace(code) && await repository.IsCodeDuplicatedAsync(code,0))
            throw new BusinessException("Mã thẻ độc giả đã tồn tại.",nameof(input.MemberCode));
        var type=await repository.GetMemberTypeAsync(input.MemberTypeId);
        if(type is not { IsActive:true }) throw new BusinessException("Loại độc giả không tồn tại hoặc đã bị ẩn.",nameof(input.MemberTypeId));
        var today=DateTime.Today;
        var defaultMonths = await settings.GetIntAsync("Member.DefaultCardValidityMonths", 12);
        var expiry=input.ExpiredAt?.Date ?? today.AddMonths(defaultMonths);
        if(expiry<=today) throw new BusinessException("Ngày hết hạn phải lớn hơn ngày đăng ký.",nameof(input.ExpiredAt));
        var member=Map(input); member.MemberCode=code; member.RegisteredAt=DateTime.Now; member.ExpiredAt=expiry;
        member.MemberStatus=DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE;
        if (string.IsNullOrWhiteSpace(code))
        {
            var generatedId = await repository.AddWithGeneratedCodeAsync(member);
            if (!generatedId.HasValue)
                throw new BusinessException("Đã hết số thứ tự cấp thẻ trong ngày. Vui lòng thử lại vào ngày mai.", nameof(input.MemberCode));
            input.MemberCode = member.MemberCode;
            return generatedId.Value;
        }

        var manualId = await repository.AddAsync(member);
        if (!manualId.HasValue)
            throw new BusinessException("Mã thẻ độc giả đã tồn tại.", nameof(input.MemberCode));
        return manualId.Value;
    }

    public async Task UpdateAsync(int id,MemberEditDto input)
    {
        var old=await GetRequiredAsync(id);
        await ValidateCommon(input, validateCode: false);
        var type=await repository.GetMemberTypeAsync(input.MemberTypeId);
        if(type==null) throw new BusinessException("Loại độc giả không tồn tại hoặc đã bị ẩn.",nameof(input.MemberTypeId));
        if(input.MemberTypeId!=old.MemberTypeId && !type.IsActive) throw new BusinessException("Loại độc giả không tồn tại hoặc đã bị ẩn.",nameof(input.MemberTypeId));
        if(input.MemberTypeId!=old.MemberTypeId && await repository.GetCurrentBorrowingCountAsync(id)>type.MaxActiveLoans)
            throw new BusinessException("Số sách đang mượn vượt quá giới hạn của loại độc giả mới.",nameof(input.MemberTypeId));
        var updated=Map(input); updated.MemberId=id; updated.MemberCode=old.MemberCode; updated.MemberTypeId=input.MemberTypeId;
        if(!await repository.UpdateAsync(updated)) throw new BusinessException("Không thể cập nhật độc giả.");
    }

    public async Task ChangeStatusAsync(int id,string status,string? reason)
    {
        var m=await GetRequiredAsync(id); var active=DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE; var suspended=DatabaseConstant.MEMBERS_MEMBERSTATUS_SUSPENDED; var closed=DatabaseConstant.MEMBERS_MEMBERSTATUS_CLOSED;
        var valid=(m.MemberStatus==active && (status==suspended||status==closed)) || (m.MemberStatus==suspended && (status==active||status==closed));
        if(!valid) throw new BusinessException("Không thể chuyển từ trạng thái hiện tại sang trạng thái đã chọn.");
        if(status==closed && await repository.GetCurrentBorrowingCountAsync(id)>0) throw new BusinessException("Cần nhận trả hết sách đang mượn trước khi đóng thẻ.");
        if(status==suspended && string.IsNullOrWhiteSpace(reason)) throw new BusinessException("Vui lòng nhập lý do tạm khóa.","Reason");
        if(!await repository.UpdateStatusAsync(id,status,status==suspended?reason!.Trim():null)) throw new BusinessException("Dữ liệu đã thay đổi, vui lòng tải lại.");
    }

    public async Task<DateTime> ExtendCardAsync(int id,int? months,DateTime? newExpiry)
    {
        var m=await GetRequiredAsync(id); if(m.MemberStatus!=DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE) throw new BusinessException("Chỉ gia hạn được thẻ đang hoạt động.");
        if((months.HasValue)==(newExpiry.HasValue)) throw new BusinessException("Chọn thêm số tháng hoặc nhập ngày hết hạn mới.");
        var today=DateTime.Today; var cap=today.AddMonths(MaxCardValidityMonths); var old=m.ExpiredAt?.Date;
        if(old.HasValue && old.Value>=cap) throw new BusinessException("Thẻ đã đạt thời hạn tối đa, không thể gia hạn thêm.");
        DateTime next;
        if(months.HasValue)
        {
            if(months<1||months>MaxRenewMonths) throw new BusinessException($"Số tháng gia hạn phải từ 1 đến {MaxRenewMonths}.");
            next=(old.HasValue && old.Value>=today ? old.Value : today).AddMonths(months.Value);
        }
        else next=newExpiry!.Value.Date;
        if(next<=today || (old.HasValue && next<=old.Value)) throw new BusinessException("Ngày hết hạn mới phải lớn hơn ngày hết hạn hiện tại và hôm nay.");
        if(next>cap) throw new BusinessException($"Ngày hết hạn không được vượt quá {cap:dd/MM/yyyy}.");
        if(!await repository.ExtendExpirationAsync(id,m.ExpiredAt,next)) throw new BusinessException("Dữ liệu đã thay đổi, vui lòng tải lại.");
        return next;
    }

    public async Task DeleteAsync(int id)
    {
        await GetRequiredAsync(id);
        if(await repository.HasLoanHistoryAsync(id)) throw new BusinessException("Độc giả đã có lịch sử mượn trả, không thể xóa. Bạn có thể chuyển trạng thái sang Đóng thẻ (Closed).");
        if(!await repository.DeleteAsync(id)) throw new BusinessException("Không thể xóa độc giả.");
    }

    private static async Task ValidateCommon(MemberEditDto d, bool validateCode = true)
    {
        d.MemberCode=d.MemberCode?.Trim()??""; d.FullName=d.FullName?.Trim()??"";
        if(validateCode && string.IsNullOrWhiteSpace(d.MemberCode)) throw new BusinessException("Vui lòng nhập mã thẻ độc giả.",nameof(d.MemberCode));
        if(validateCode && d.MemberCode.Length>50) throw new BusinessException("Mã thẻ tối đa 50 ký tự.",nameof(d.MemberCode));
        if(string.IsNullOrWhiteSpace(d.FullName)) throw new BusinessException("Vui lòng nhập họ và tên.",nameof(d.FullName));
        if(d.DateOfBirth?.Date>DateTime.Today) throw new BusinessException("Ngày sinh không được ở tương lai.",nameof(d.DateOfBirth));
        if(d.Gender is not (null or "" or "Male" or "Female" or "Other")) throw new BusinessException("Giới tính không hợp lệ.",nameof(d.Gender));
        await Task.CompletedTask;
    }
    private static Member Map(MemberEditDto d)=>new(){MemberCode=d.MemberCode,MemberTypeId=d.MemberTypeId,FullName=d.FullName,DateOfBirth=d.DateOfBirth,Gender=string.IsNullOrWhiteSpace(d.Gender)?null:d.Gender,Email=EmptyToNull(d.Email),Phone=EmptyToNull(d.Phone),Address=EmptyToNull(d.Address),Organization=EmptyToNull(d.Organization),Notes=EmptyToNull(d.Notes)};
    private static string? EmptyToNull(string? s)=>string.IsNullOrWhiteSpace(s)?null:s.Trim();
}
