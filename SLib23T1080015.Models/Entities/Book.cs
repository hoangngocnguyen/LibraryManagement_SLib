using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Đầu sách: thông tin thư mục chung của một tựa sách (bảng Books). Mỗi đầu sách có nhiều bản sao vật lý, xem <see cref="BookCopy"/>.
    /// </summary>
    public class Book
    {
        /// <summary>
        /// Mã đầu sách (khóa chính, tự tăng).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã ISBN. Duy nhất khi có giá trị.
        /// </summary>
        public string? ISBN { get; set; }

        /// <summary>
        /// Nhan đề chính.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Nhan đề phụ.
        /// </summary>
        public string? Subtitle { get; set; }

        /// <summary>
        /// Mã nhà xuất bản (khóa ngoại tới <see cref="Publisher"/>).
        /// </summary>
        public int? PublisherId { get; set; }

        /// <summary>
        /// Mã ngôn ngữ (khóa ngoại tới <see cref="Language"/>).
        /// </summary>
        public int? LanguageId { get; set; }

        /// <summary>
        /// Năm xuất bản, trong khoảng 1000 đến 9999.
        /// </summary>
        public short? PublicationYear { get; set; }

        /// <summary>
        /// Lần xuất bản / phiên bản.
        /// </summary>
        public string? Edition { get; set; }

        /// <summary>
        /// Tóm tắt nội dung sách.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Số trang, phải lớn hơn 0.
        /// </summary>
        public int? PageCount { get; set; }

        /// <summary>
        /// Đường dẫn ảnh bìa.
        /// </summary>
        public string? CoverImagePath { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Thời điểm tạo bản ghi.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Thời điểm cập nhật gần nhất.
        /// </summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
