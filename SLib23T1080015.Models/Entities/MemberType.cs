using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Loại bạn đọc kèm chính sách mượn tương ứng (bảng MemberTypes).
    /// </summary>
    public class MemberType
    {
        /// <summary>
        /// Mã loại bạn đọc (khóa chính, tự tăng).
        /// </summary>
        public int MemberTypeId { get; set; }

        /// <summary>
        /// Tên loại bạn đọc, duy nhất.
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// Số cuốn sách tối đa được mượn cùng lúc, không âm. Mặc định là 3.
        /// </summary>
        public int MaxActiveLoans { get; set; }

        /// <summary>
        /// Thời hạn mượn tính bằng ngày, phải lớn hơn 0. Mặc định là 14.
        /// </summary>
        public int LoanPeriodDays { get; set; }

        /// <summary>
        /// Số lần gia hạn tối đa, không âm. Mặc định là 0.
        /// </summary>
        public int MaxRenewals { get; set; }

        public int RenewalDays { get; set; }

        public bool AllowDuplicateBook { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
