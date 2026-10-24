using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Liên kết nhiều - nhiều giữa sách và thể loại (bảng BookCategories). Khóa chính gồm <see cref="BookId"/> và <see cref="CategoryId"/>.
    /// </summary>
    public class BookCategory
    {
        /// <summary>
        /// Mã đầu sách (khóa ngoại tới <see cref="Book"/>, một phần khóa chính).
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Mã thể loại (khóa ngoại tới <see cref="Category"/>, một phần khóa chính).
        /// </summary>
        public int CategoryId { get; set; }
    }
}
