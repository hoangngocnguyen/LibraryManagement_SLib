using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Tác giả của đầu sách (bảng Authors).
    /// </summary>
    public class Author
    {
        /// <summary>
        /// Mã tác giả (khóa chính, tự tăng).
        /// </summary>
        public int AuthorId { get; set; }

        /// <summary>
        /// Tên tác giả.
        /// </summary>
        public string AuthorName { get; set; } = string.Empty;

        /// <summary>
        /// Tiểu sử tác giả.
        /// </summary>
        public string? Biography { get; set; }

        /// <summary>
        /// Ngày sinh.
        /// </summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>
        /// Ngày mất. Nếu có giá trị thì không được trước <see cref="BirthDate"/>.
        /// </summary>
        public DateTime? DeathDate { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
