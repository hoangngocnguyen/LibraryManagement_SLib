using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Ngôn ngữ của sách (bảng Languages).
    /// </summary>
    public class Language
    {
        /// <summary>
        /// Mã ngôn ngữ (khóa chính, tự tăng).
        /// </summary>
        public int LanguageId { get; set; }

        /// <summary>
        /// Mã ngôn ngữ nghiệp vụ, duy nhất (ví dụ: vi, en).
        /// </summary>
        public string LanguageCode { get; set; } = string.Empty;

        /// <summary>
        /// Tên ngôn ngữ.
        /// </summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
