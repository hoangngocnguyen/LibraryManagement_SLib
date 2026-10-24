using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Nhà xuất bản của đầu sách (bảng Publishers).
    /// </summary>
    public class Publisher
    {
        /// <summary>
        /// Mã nhà xuất bản (khóa chính, tự tăng).
        /// </summary>
        public int PublisherId { get; set; }

        /// <summary>
        /// Tên nhà xuất bản.
        /// </summary>
        public string PublisherName { get; set; } = string.Empty;

        /// <summary>
        /// Địa chỉ nhà xuất bản.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Số điện thoại liên hệ.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ email liên hệ.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Địa chỉ website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>true</c>: đang dùng; <c>false</c>: đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Thời điểm tạo bản ghi.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
