using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IMemberRepository
{
    Task<(IList<MemberListDto> Items, int TotalCount)> SearchAsync(MemberSearchFilter filter);
    Task<MemberDetailDto?> GetDetailAsync(int memberId);
    Task<IList<MemberDetailDto>> GetCardPrintDetailsAsync(IReadOnlyCollection<int> memberIds);
    Task<Member?> GetByIdAsync(int memberId);
    Task<Member?> GetByCodeAsync(string memberCode);
    Task<int?> AddAsync(Member member);
    Task<int?> AddWithGeneratedCodeAsync(Member member);
    Task<bool> UpdateAsync(Member member);
    Task<bool> UpdateStatusAsync(int memberId, string status, string? notes = null);
    Task<bool> ExtendExpirationAsync(int memberId, DateTime? oldExpirationDate, DateTime newExpirationDate);
    Task<bool> IsCodeDuplicatedAsync(string memberCode, int excludeMemberId);
    Task<bool> HasLoanHistoryAsync(int memberId);
    Task<bool> DeleteAsync(int memberId);
    Task<int> GetCurrentBorrowingCountAsync(int memberId);
    Task<MemberType?> GetMemberTypeAsync(int memberTypeId);
    Task<IList<MemberType>> GetActiveMemberTypesAsync();
}
