using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Phiếu mượn (phần đầu của một giao dịch mượn): ai mượn, lúc nào, trạng thái phiếu (bảng Loans). Chi tiết từng bản sao nằm ở <see cref="LoanItem"/>.
    /// </summary>
    public class Loan
    {
        /// <summary>
        /// Mã phiếu mượn (khóa chính, tự tăng).
        /// </summary>
        public int LoanId { get; set; }

        /// <summary>
        /// Số phiếu mượn nghiệp vụ, duy nhất.
        /// </summary>
        public string LoanCode { get; set; } = string.Empty;

        /// <summary>
        /// Mã bạn đọc mượn (khóa ngoại tới <see cref="Member"/>).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Mã nhân viên lập phiếu (khóa ngoại tới <see cref="Employee"/>).
        /// </summary>
        public int? EmployeeId { get; set; }

        /// <summary>
        /// Thời điểm mượn.
        /// </summary>
        public DateTime BorrowedAt { get; set; }

        /// <summary>
        /// Trạng thái phiếu: Active, Completed, Cancelled. Mặc định là Active.
        /// </summary>
        public string LoanStatus { get; set; } = string.Empty;

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
