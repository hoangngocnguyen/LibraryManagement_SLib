namespace SLib23T1080015.Models.DTOs
{
    public class LoanEligibilityResult
    {
        public bool Eligible { get; set; }
        public string? ErrorMessage { get; set; }
        public int MaxActiveLoans { get; set; }
        public int CurrentActiveLoans { get; set; }
        public int AllowedLoanCount { get; set; }
        public int LoanPeriodDays { get; set; }
    }
}
