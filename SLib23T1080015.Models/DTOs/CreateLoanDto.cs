namespace SLib23T1080015.Models.DTOs
{
    public class CreateLoanDto
    {
        public int MemberId { get; set; }
        public int? EmployeeId { get; set; }
        public string? Notes { get; set; }
        public List<int> BookCopyIds { get; set; } = new();
    }
}
