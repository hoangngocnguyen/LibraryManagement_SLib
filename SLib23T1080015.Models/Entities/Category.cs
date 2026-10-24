using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Thể loại / chủ đề sách, tổ chức theo cấu trúc cây cha - con (bảng Categories).
    /// </summary>
    public class Category
    {
        /// <summary>
        /// Mã thể loại (khóa chính, tự tăng).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Tên thể loại.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Mã thể loại cha. <c>null</c> nếu là thể loại gốc. Không được trùng với <see cref="CategoryId"/>.
        /// </summary>
        public int? ParentCategoryId { get; set; }

        /// <summary>
        /// Mô tả thể loại.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
