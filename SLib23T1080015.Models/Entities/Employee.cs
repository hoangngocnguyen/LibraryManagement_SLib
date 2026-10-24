using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Nhân viên thư viện, đồng thời là người đăng nhập hệ thống (bảng Employees).
    /// </summary>
    public class Employee
    {
        /// <summary>
        /// Mã nhân viên (khóa chính, tự tăng).
        /// </summary>
        public int EmployeeId { get; set; }

        /// <summary>
        /// Tên (phần tên gọi) của nhân viên.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Họ và tên đệm của nhân viên.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Ngày sinh.
        /// </summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>
        /// Email của nhân viên, dùng làm tên đăng nhập.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Số điện thoại.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Địa chỉ.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Mật khẩu. Không lưu mật khẩu thô; nên lưu chuỗi đã băm (cột CSDL hiện là nvarchar(50), cần mở rộng nếu dùng BCrypt).
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Trạng thái làm việc. <c>true</c>: đang làm việc; <c>false</c>: đã nghỉ việc (bị khóa tài khoản).
        /// </summary>
        public bool IsWorking { get; set; }
    }
}
