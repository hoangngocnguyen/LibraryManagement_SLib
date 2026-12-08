using SLib23T1080015.Models.Constants;

namespace SLib23T1080015.Models.DTOs
{
    public class ReturnBookItemDto
    {
        public int LoanItemId { get; set; }
        public string ItemStatus { get; set; } = DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED; // Returned hoặc Lost
        public string ReturnCondition { get; set; } = DatabaseConstant.LOANITEMS_RETURNCONDITION_GOOD;
        public string? Notes { get; set; }
    }

    public class ReturnMultipleItemsDto
    {
        public List<ReturnBookItemDto> Items { get; set; } = new();
    }
}
