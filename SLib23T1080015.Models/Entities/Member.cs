using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Bạn đọc (thành viên thư viện) và trạng thái thẻ (bảng Members).
    /// </summary>
    public class Member
    {
        /// <summary>
        /// Mã bạn đọc (khóa chính, tự tăng).
        /// </summary>
        public int MemberId { get; set; }

        /// <summary>
        /// Mã thẻ bạn đọc, duy nhất.
        /// </summary>
        public string MemberCode { get; set; } = string.Empty;

        /// <summary>
        /// Mã loại bạn đọc (khóa ngoại tới <see cref="MemberType"/>).
        /// </summary>
        public int MemberTypeId { get; set; }

        /// <summary>
        /// Họ và tên.
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Ngày sinh.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Giới tính: Male, Female, Other.
        /// </summary>
        public string? Gender { get; set; }

        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Số điện thoại.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Đơn vị / khoa / lớp.
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Thời điểm đăng ký thẻ.
        /// </summary>
        public DateTime RegisteredAt { get; set; }

        /// <summary>
        /// Ngày hết hạn thẻ, không trước ngày đăng ký. <c>null</c> nghĩa là không giới hạn.
        /// </summary>
        public DateTime? ExpiredAt { get; set; }

        /// <summary>
        /// Trạng thái thẻ: Active, Suspended, Expired, Closed. Mặc định là Active.
        /// </summary>
        public string MemberStatus { get; set; } = string.Empty;

        /// <summary>
        /// Ghi chú.
        /// </summary>
        public string? Notes { get; set; }
    }
}
