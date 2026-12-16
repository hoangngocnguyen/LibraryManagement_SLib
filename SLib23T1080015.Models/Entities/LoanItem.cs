using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Chi tiết phiếu mượn: mỗi dòng là một bản sao sách thuộc một phiếu, có hạn trả, thời điểm trả và tình trạng khi trả riêng (bảng LoanItems).
    /// </summary>
    public class LoanItem
    {
        /// <summary>
        /// Mã dòng chi tiết (khóa chính, tự tăng).
        /// </summary>
        public int LoanItemId { get; set; }

        /// <summary>
        /// Mã phiếu mượn (khóa ngoại tới <see cref="Loan"/>).
        /// </summary>
        public int LoanId { get; set; }

        /// <summary>
        /// Mã bản sao được mượn (khóa ngoại tới <see cref="BookCopy"/>).
        /// </summary>
        public int BookCopyId { get; set; }

        /// <summary>Tình trạng bản sao tại thời điểm lập phiếu mượn.</summary>
        public string? BorrowCondition { get; set; }

        /// <summary>
        /// Hạn trả.
        /// </summary>
        public DateTime DueAt { get; set; }

        /// <summary>
        /// Thời điểm trả hoặc ghi nhận mất. Phải là <c>null</c> khi <see cref="ItemStatus"/> là Borrowed, và phải có giá trị khi là Returned hoặc Lost.
        /// </summary>
        public DateTime? ReturnedAt { get; set; }

        /// <summary>
        /// Trạng thái dòng: Borrowed, Returned, Lost. Mặc định là Borrowed.
        /// </summary>
        public string ItemStatus { get; set; } = string.Empty;

        /// <summary>
        /// Tình trạng sách khi trả: New, Good, Fair, Damaged.
        /// </summary>
        public string? ReturnCondition { get; set; }

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }

    }
}
