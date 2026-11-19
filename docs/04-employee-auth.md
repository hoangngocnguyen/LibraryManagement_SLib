# Đặc Tả Kỹ Thuật & Kế Hoạch Triển Khai: Phân Hệ Nhân Viên & Xác Thực (Employee & Auth)

> **Mục tiêu module:** Quản lý tài khoản nhân viên thư viện (Employees), chức năng Đăng nhập / Đăng xuất an toàn bằng Cookie Authentication của ASP.NET Core, mã hóa mật khẩu, đổi mật khẩu và quản lý trạng thái tài khoản (`IsWorking`).

---

## 1. Nghiệp Vụ & Quy Trình Xử Lý

### 1.1. Luồng Xác thực (Authentication Flow)

```mermaid
sequenceDiagram
    actor Employee as Nhân viên
    participant UI as Giao diện Web
    participant Auth as AccountController
    participant Svc as EmployeeService
    participant DB as SQL Server

    Employee->>UI: Nhập Email & Mật khẩu
    UI->>Auth: POST /Account/Login
    Auth->>Svc: AuthenticateAsync(email, password)
    Svc->>DB: Lấy Employee theo Email
    DB-->>Svc: Employee record
    Svc->>Svc: Kiểm tra IsWorking == true
    Svc->>Svc: So khớp Password (BCrypt / SHA256)
    alt Hợp lệ
        Svc-->>Auth: Employee entity
        Auth->>Auth: Tạo ClaimsPrincipal & Ghi nhận Cookie
        Auth-->>UI: Chuyển hướng về Dashboard / Trang chủ
    else Không hợp lệ / Đã nghỉ việc
        Svc-->>Auth: Ném ngoại lệ / null
        Auth-->>UI: Hiển thị lỗi đăng nhập
    end
```

### 1.2. Quy tắc nghiệp vụ

1. **Tài khoản đăng nhập**:
   - Dùng `Email` làm tên đăng nhập. Email là duy nhất trong bảng `Employees`.
2. **Mật khẩu**:
   - Giai đoạn hiện tại lưu mật khẩu dạng chữ do cột `Employees.Password` đang là `nvarchar(50)` và theo quyết định triển khai.
   - Kế hoạch chuyển sang hash an toàn được hoãn; cần cập nhật schema và triển khai migration mật khẩu riêng sau.
3. **Trạng thái tài khoản (`IsWorking`)**:
   - `IsWorking = true`: Đang làm việc, được phép đăng nhập.
   - `IsWorking = false`: Đã nghỉ việc / bị vô hiệu hóa, tự động chặn đăng nhập ngay lập tức.
4. **Phân quyền truy cập**:
   - Các trang Quản lý sách, Độc giả, Mượn trả yêu cầu phải đăng nhập (`[Authorize]`).
   - Nếu chưa đăng nhập, tự động chuyển hướng về `/Account/Login?ReturnUrl=...`.

---

## 2. Thiết Kế DTOs & Models (`SLib23T1080015.Models`)

Tạo các class trong `SLib23T1080015.Models/DTOs`:

### 2.1. `LoginDto.cs`
```csharp
using System.ComponentModel.DataAnnotations;

namespace SLib23T1080015.Models.DTOs
{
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
}
```

### 2.2. `ChangePasswordDto.cs`
```csharp
using System.ComponentModel.DataAnnotations;

namespace SLib23T1080015.Models.DTOs
{
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
        [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Compare("NewPassword", ErrorMessage = "Xác nhận mật khẩu mới không khớp.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
```

### 2.3. `EmployeeEditDto.cs` & `EmployeeListDto.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class EmployeeEditDto
    {
        public int EmployeeId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime? DateOfBirth { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Password { get; set; } // Để trống nếu không muốn đổi khi edit
        public bool IsWorking { get; set; } = true;
    }

    public class EmployeeListDto
    {
        public int EmployeeId { get; set; }
        public string FullName => $"{LastName} {FirstName}".Trim();
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool IsWorking { get; set; }
        public int CreatedLoansCount { get; set; } // Số phiếu mượn nhân viên đã lập
    }
}
```

---

## 3. Thiết Kế Data Layer (`DataLayer.Interfaces` & `DataLayer.SQLServer`)

### 3.1. Interface: `IEmployeeRepository.cs`
```csharp
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface IEmployeeRepository
    {
        Task<IList<EmployeeListDto>> ListAsync(string? searchKeyword);
        Task<Employee?> GetByIdAsync(int employeeId);
        Task<Employee?> GetByEmailAsync(string email);
        Task<int> AddAsync(Employee employee);
        Task<bool> UpdateAsync(Employee employee);
        Task<bool> UpdatePasswordAsync(int employeeId, string password);
        Task<bool> UpdateStatusAsync(int employeeId, bool isWorking);
        Task<bool> IsEmailDuplicatedAsync(string email, int excludeEmployeeId);
    }
}
```

---

## 4. Thiết Kế Business Layer (`SLib23T1080015.BusinessLayer`)

Tạo `EmployeeService.cs`:

### 4.1. Nghiệp vụ:
- `Task<Employee?> AuthenticateAsync(string email, string password)`:
  - Tra cứu nhân viên theo `email`.
  - Kiểm tra `IsWorking == true`. Nếu `false` -> Ném `InvalidOperationException("Tài khoản này đã bị khóa hoặc nhân viên đã thôi việc.")`.
  - So sánh mật khẩu dạng chữ trong giai đoạn hiện tại; chuyển sang hash ở bước nâng cấp sau.
- `Task ChangePasswordAsync(int employeeId, string oldPassword, string newPassword)`:
  - Kiểm tra mật khẩu cũ.
  - Băm mật khẩu mới và lưu vào database.
- `Task<int> CreateEmployeeAsync(EmployeeEditDto dto)`:
  - Kiểm tra trùng email.
  - Băm mật khẩu mặc định nếu có.

---

## 5. Thiết Kế Web App (`SLib23T1080015.WebApp`)

### 5.1. Cấu hình Cookie Authentication trong `Program.cs`
```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
```

### 5.2. Controller: `AccountController.cs` & `EmployeeController.cs`

| Method | URL | Chức năng | Ghi chú |
| :--- | :--- | :--- | :--- |
| `GET` | `/Account/Login` | Màn hình đăng nhập | Giao diện tối giản, đẹp mắt |
| `POST` | `/Account/Login` | Xử lý đăng nhập | Set Claims: NameIdentifier, Name, Email |
| `POST` | `/Account/Logout` | Đăng xuất | Xóa Cookie phiên làm việc |
| `GET` | `/Account/Profile` | Trang cá nhân nhân viên | Xem thông tin, đổi mật khẩu |
| `POST` | `/Account/ChangePassword`| Xử lý đổi mật khẩu | Đổi mật khẩu của người đang đăng nhập |
| `GET` | `/Employee` | Danh sách nhân viên | Quản lý nhân viên (Admin) |
| `POST` | `/Employee/Create` | Thêm nhân viên mới | Tạo tài khoản |

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

Khi bạn muốn triển khai module này, hãy tag file này và yêu cầu triển khai theo các bước sau:

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo `LoginDto.cs`, `ChangePasswordDto.cs`, `EmployeeEditDto.cs`, `EmployeeListDto.cs`.
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Tạo interface `IEmployeeRepository.cs`.
  - [ ] Cài đặt `EmployeeRepository.cs` với Dapper trong `DataLayer.SQLServer`.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `EmployeeService.cs` với logic mật khẩu hiện tại và authenticate; hoãn hash đến khi schema được nâng cấp.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Cấu hình Auth & Controller)**:
  - [ ] Cấu hình Cookie Authentication trong `Program.cs` (`builder.Services.AddAuthentication(...)` & `app.UseAuthentication()`).
  - [ ] Tạo `AccountController.cs` (Login, Logout, ChangePassword).
  - [ ] Cập nhật `EmployeeController.cs` quản lý nhân viên.
- [ ] **Bước 5 (WebApp - Views & Layout)**:
  - [ ] Thiết kế View đăng nhập riêng biệt `Views/Account/Login.cshtml` (không dùng chung layout chính).
  - [ ] Cập nhật `_Layout.cshtml` hiển thị thông tin nhân viên đăng nhập ở góc trên bên phải + Nút Đăng xuất.
  - [ ] Tạo trang đổi mật khẩu `Views/Account/ChangePassword.cshtml`.
- [ ] **Bước 6 (Kiểm thử)**:
  - [ ] Kiểm thử đăng nhập sai mật khẩu / tài khoản bị vô hiệu hóa.
  - [ ] Kiểm thử đăng nhập thành công và ghi nhận `EmployeeId` khi mượn sách.

