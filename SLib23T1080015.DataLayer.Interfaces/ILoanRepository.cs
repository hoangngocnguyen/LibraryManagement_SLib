using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface ILoanRepository
    {
        Task<(IList<LoanListDto> Items, int TotalCount)> SearchAsync(LoanSearchFilter filter);
        Task<LoanDetailDto?> GetDetailAsync(int loanId);
        Task<Loan?> GetByIdAsync(int loanId);
        Task<LoanItem?> GetItemByIdAsync(int loanItemId);
        Task<int> GetRenewalCountAsync(int loanItemId);
        Task<int> GetActiveLoanItemCountByMemberIdAsync(int memberId);
        Task<bool> HasOverdueItemsAsync(int memberId);
        Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId);
        
        // Thao tác nghiệp vụ dùng Transaction
        Task<int> CreateLoanAsync(Loan loan, List<LoanItem> items);
        Task<bool> ReturnItemAsync(int loanItemId, DateTime returnDate, string status, string? returnCondition, string? notes);
        Task<bool> UpdateLoanStatusAsync(int loanId, string status);
        Task<DateTime?> RenewItemAsync(int loanItemId, int? employeeId, int renewalDays, int maxRenewals, DateTime today);
        Task<LoanItemDetailDto?> FindActiveItemByBarcodeAsync(string barcode);
        Task<PagedResult<ActiveReturnItemDto>> GetActiveReturnItemsAsync(string? searchKeyword, string? sortBy, string? sortDirection, int pageIndex = 1, int pageSize = 10);

        // Tra cứu mở rộng phục vụ UI
        Task<PagedResult<RecentReturnDto>> GetRecentReturnsAsync(int pageIndex = 1, int pageSize = 10, string? searchKeyword = null);
        Task<IList<AvailableBookCopyDto>> SearchAvailableCopiesAsync(string? keyword, int limit = 20);
        Task<IList<AvailableBookCopyDto>> GetCopySelectionByIdsAsync(IEnumerable<int> bookCopyIds);
        Task<IList<BookCopyLoanHistoryDto>> GetHistoryByBookCopyIdAsync(int bookCopyId);
    }
}
