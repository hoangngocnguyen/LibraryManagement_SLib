using System.ComponentModel.DataAnnotations;

namespace SLib23T1080015.Models.DTOs;

public class LoginDto
{
    [Required(ErrorMessage = "Vui lòng nhập Email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ChangePasswordDto
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
    [StringLength(50, ErrorMessage = "Mật khẩu tối đa 50 ký tự.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class EmployeeEditDto
{
    public int EmployeeId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tên.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    public string FirstName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập họ và tên đệm.")]
    [StringLength(100, ErrorMessage = "Họ và tên đệm tối đa 100 ký tự.")]
    public string LastName { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập Email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string? Phone { get; set; }
    [StringLength(255)]
    public string? Address { get; set; }
    [DataType(DataType.Password)]
    [StringLength(50, ErrorMessage = "Mật khẩu tối đa 50 ký tự.")]
    public string? Password { get; set; }
    [DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
    public bool IsWorking { get; set; } = true;
    /// <summary>Danh sách RoleId được chọn trong form thêm/sửa nhân viên</summary>
    public List<int> SelectedRoleIds { get; set; } = new();
}

public class EmployeeListDto
{
    public int EmployeeId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{LastName} {FirstName}".Trim();
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsWorking { get; set; }
    public int CreatedLoansCount { get; set; }
    /// <summary>Danh sách vai trò dạng chuỗi, ví dụ: "ADMIN, EMPLOYEE"</summary>
    public string RolesSummary { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
}
