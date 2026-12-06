using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Bản sao sách: từng cuốn sách vật lý của một đầu sách, định danh bằng mã vạch (bảng BookCopies). Đây là đối tượng thực tế được cho mượn.
    /// </summary>
    public class BookCopy
    {
        /// <summary>
        /// Mã bản sao (khóa chính, tự tăng).
        /// </summary>
        public int BookCopyId { get; set; }

        /// <summary>
        /// Mã đầu sách (khóa ngoại tới <see cref="Book"/>).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã đợt nhập kho, nếu bản sao thuộc một đợt nhập.
        /// </summary>
        public int? BatchId { get; set; }

        /// <summary>Chi tiết đầu sách trong phiếu nhập.</summary>
        public int? BatchItemId { get; set; }

        /// <summary>
        /// Mã vạch dán trên sách, duy nhất.
        /// </summary>
        public string Barcode { get; set; } = string.Empty;

        /// <summary>
        /// Mã vị trí lưu trữ (khóa ngoại tới <see cref="Location"/>).
        /// </summary>
        public int? LocationId { get; set; }

        /// <summary>
        /// Ngày nhập kho.
        /// </summary>
        public DateTime? AcquisitionDate { get; set; }

        /// <summary>
        /// Giá nhập, không âm.
        /// </summary>
        public decimal? AcquisitionPrice { get; set; }

        /// <summary>
        /// Tình trạng vật lý: New, Good, Fair, Damaged. Mặc định là Good.
        /// </summary>
        public string CopyCondition { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái lưu thông: Available, OnLoan, Reserved, Lost, Withdrawn. Mặc định là Available.
        /// </summary>
        public string CopyStatus { get; set; } = string.Empty;

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }

        /// <summary>
        /// Trạng thái hoạt động (false = đã xóa mềm).
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
