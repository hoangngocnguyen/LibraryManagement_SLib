using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Vị trí lưu trữ vật lý của bản sao sách: tầng, phòng, kệ (bảng Locations).
    /// </summary>
    public class Location
    {
        /// <summary>
        /// Mã vị trí (khóa chính, tự tăng).
        /// </summary>
        public int LocationId { get; set; }

        /// <summary>
        /// Mã vị trí nghiệp vụ, duy nhất.
        /// </summary>
        public string LocationCode { get; set; } = string.Empty;

        /// <summary>
        /// Tên vị trí.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Tầng.
        /// </summary>
        public string? Floor { get; set; }

        /// <summary>
        /// Phòng.
        /// </summary>
        public string? Room { get; set; }

        /// <summary>
        /// Kệ.
        /// </summary>
        public string? Shelf { get; set; }

        /// <summary>
        /// Mô tả vị trí.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Trạng thái sử dụng. <c>false</c> nghĩa là đã ẩn (xóa mềm).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
