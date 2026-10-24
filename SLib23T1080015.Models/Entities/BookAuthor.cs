using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Liên kết nhiều - nhiều giữa sách và tác giả (bảng BookAuthors). Khóa chính gồm <see cref="BookId"/> và <see cref="AuthorId"/>.
    /// </summary>
    public class BookAuthor
    {
        /// <summary>
        /// Mã đầu sách (khóa ngoại tới <see cref="Book"/>, một phần khóa chính).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã tác giả (khóa ngoại tới <see cref="Author"/>, một phần khóa chính).
        /// </summary>
        public int AuthorId { get; set; }

        /// <summary>
        /// Thứ tự của tác giả trên sách, phải lớn hơn 0. Mặc định là 1.
        /// </summary>
        public short AuthorOrder { get; set; }

        /// <summary>
        /// Vai trò đóng góp (ví dụ: tác giả, dịch giả, biên tập).
        /// </summary>
        public string? Contribution { get; set; }
    }
}
