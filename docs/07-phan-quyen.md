# Kế Hoạch & Thiết Kế Chi Tiết: Phân Hệ Xác Thực & Phân Quyền (Authentication & Authorization)

> **Cập nhật theo Database DDL thực tế:** Áp dụng cấu trúc phân quyền quan hệ nhiều - nhiều (N - N) giữa `Employees` và `Roles` thông qua bảng trung gian `EmployeeRoles` tại [`docs/sql/02-update_role.sql`](file:///e:/HocTap/N4/HK1/LapTrinhWebUngDung/SLib23T1080015/docs/sql/02-update_role.sql).

---

## I. Cấu Trúc Cơ Sở Dữ Liệu Thực Tế (`02-update_role.sql`)

Hệ thống phân quyền được thiết kế theo quan hệ nhiều - nhiều (N - N), một nhân viên có thể sở hữu một hoặc nhiều vai trò:

```mermaid
erDiagram
    Employees ||--o{ EmployeeRoles : "sở hữu"
    Roles ||--o{ EmployeeRoles : "được gán"

    Employees {
        int EmployeeId PK
        string FirstName
        string LastName
        string Email
        string Password
        bool IsWorking
    }

    Roles {
        int RoleID PK
        string Name UK "ADMIN, EMPLOYEE"
        string Description
    }

    EmployeeRoles {
        int EmployeeId PK, FK
        int RoleId PK, FK
        datetime AssignedAt
    }
```

- **`Roles`**:
  - `RoleID` (INT, Identity, PK)
  - `Name` (NVARCHAR(50), UK): Giá trị chuẩn viết hoa là `'ADMIN'` và `'EMPLOYEE'`
  - `Description` (NVARCHAR(255))
- **`EmployeeRoles`**:
  - `EmployeeId` (INT, FK -> `Employees.EmployeeId`)
  - `RoleId` (INT, FK -> `Roles.RoleID`)
  - `AssignedAt` (DATETIME)
  - Khóa chính kép: `PK_EmployeeRoles (EmployeeId, RoleId)`

---

## II. Kế Hoạch Thực Thi Chi Tiết Từng Tầng

```
┌────────────────────────────────────────────────────────────────────────┐
│                        KIẾN TRÚC AUTHEN & AUTHORIZE                    │
├─────────────────────────┬────────────────────────┬─────────────────────┤
│ 1. Data Layer           │ 2. Business Layer      │ 3. WebApp & UI      │
│ • Model: Role,          │ • AuthenticateAsync    │ • WebSecurityModels │
│   EmployeeRole          │   (nạp roles từ DB)    │ • AccountController │
│ • IEmployeeRepository:  │ • Create / Update      │ • EmployeeController│
│   GetRolesByEmployeeId  │   Employee có roles    │ • Ẩn/Hiện Sidebar   │
│   UpdateRoles (Tx)      │ • GetRolesAsync        │ • Header Badge Role │
└─────────────────────────┴────────────────────────┴─────────────────────┘
```

---

### 1. Tầng Models & Entities (`SLib23T1080015.Models`)

#### 1.1. Tạo mới Entity: `SLib23T1080015.Models/Entities/Role.cs`
```csharp
namespace SLib23T1080015.Models.Entities
{
    public class Role
    {
        public int RoleId { get; set; }
        public string Name { get; set; } = string.Empty; // 'ADMIN', 'EMPLOYEE'
        public string? Description { get; set; }
    }
}
```

#### 1.2. Tạo mới Entity: `SLib23T1080015.Models/Entities/EmployeeRole.cs`
```csharp
namespace SLib23T1080015.Models.Entities
{
    public class EmployeeRole
    {
        public int EmployeeId { get; set; }
        public int RoleId { get; set; }
        public DateTime AssignedAt { get; set; } = DateTime.Now;
    }
}
```

#### 1.3. Cập nhật DTOs: `SLib23T1080015.Models/DTOs/EmployeeDtos.cs`
- **`EmployeeListDto`**: Thêm cột hiển thị danh sách vai trò trên bảng:
  ```csharp
  public string RolesSummary { get; set; } = string.Empty; // Ví dụ: "ADMIN, EMPLOYEE"
  public List<string> Roles { get; set; } = new();
  ```
- **`EmployeeEditDto`**: Thêm danh sách chọn vai trò khi tạo mới hoặc cập nhật nhân viên:
  ```csharp
  public List<int> SelectedRoleIds { get; set; } = new(); // Checkbox danh sách role
  ```

---

### 2. Tầng Bảo Mật & Claim Mapping (`SLib23T1080015.WebApp`)

Cập nhật [`SLib23T1080015.WebApp/WebSecurityModels.cs`](file:///e:/HocTap/N4/HK1/LapTrinhWebUngDung/SLib23T1080015/SLib23T1080015.WebApp/WebSecurityModels.cs) để đồng bộ với cơ sở dữ liệu và tương thích hai chiều với chuẩn ASP.NET Core:

#### 2.1. Chuẩn hóa Hằng Số Role:
```csharp
public class WebUserRoles
{        
    /// <summary>
    /// Quản trị viên hệ thống (khớp giá trị 'ADMIN' trong CSDL)
    /// </summary>
    public const string Administrator = "ADMIN";  

    /// <summary>
    /// Nhân viên thư viện (khớp giá trị 'EMPLOYEE' trong CSDL)
    /// </summary>
    public const string Employee = "EMPLOYEE";    
}
```

#### 2.2. Chuẩn hóa `WebUserData.Claims` (Claim Mapping 2 chiều):
Cung cấp cả `ClaimTypes` chuẩn của .NET và custom name để:
- `@User.Identity?.Name` và `@User.FindFirst(ClaimTypes.Email)` hoạt động chuẩn.
- `[Authorize(Roles = WebUserRoles.Administrator)]` và `User.IsInRole(...)` nhận diện đúng.
- `User.GetUserData()` đọc được dữ liệu.

```csharp
private List<Claim> Claims
{
    get
    {
        var claims = new List<Claim>
        {
            // Standard Claims (cho ASP.NET Core)
            new(ClaimTypes.NameIdentifier, UserId ?? ""),
            new(ClaimTypes.Name, DisplayName ?? UserName ?? ""),
            new(ClaimTypes.Email, Email ?? ""),

            // Custom Claims (cho User.GetUserData())
            new(nameof(UserId), UserId ?? ""),
            new(nameof(UserName), UserName ?? ""),
            new(nameof(DisplayName), DisplayName ?? ""),
            new(nameof(Email), Email ?? "")
        };

        if (Roles != null)
        {
            foreach (var role in Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        return claims;
    }
}
```

---

### 3. Tầng Truy Cập Dữ Liệu (`SLib23T1080015.DataLayer`)

#### 3.1. Mở rộng `IEmployeeRepository.cs`:
```csharp
public interface IEmployeeRepository
{
    Task<IList<EmployeeListDto>> ListAsync(string? searchKeyword);
    Task<Employee?> GetByIdAsync(int employeeId);
    Task<Employee?> GetByEmailAsync(string email);
    Task<int> AddAsync(Employee employee, IEnumerable<int> roleIds);
    Task<bool> UpdateAsync(Employee employee, IEnumerable<int> roleIds);
    Task<bool> UpdatePasswordAsync(int employeeId, string password);
    Task<bool> UpdateStatusAsync(int employeeId, bool isWorking);
    Task<bool> IsEmailDuplicatedAsync(string email, int excludeEmployeeId);

    // Bổ sung các phương thức phân quyền N-N
    Task<IList<string>> GetRolesByEmployeeIdAsync(int employeeId);
    Task<IList<int>> GetRoleIdsByEmployeeIdAsync(int employeeId);
    Task<IList<Role>> GetAllRolesAsync();
}
```

#### 3.2. Cài đặt Dapper trong `EmployeeRepository.cs`:
1. **Lấy danh sách vai trò của một nhân viên:**
   ```sql
   SELECT r.Name
   FROM dbo.Roles r
   JOIN dbo.EmployeeRoles er ON r.RoleID = er.RoleId
   WHERE er.EmployeeId = @employeeId;
   ```
2. **Lấy danh sách RoleId của nhân viên (cho màn hình Edit):**
   ```sql
   SELECT RoleId FROM dbo.EmployeeRoles WHERE EmployeeId = @employeeId;
   ```
3. **Lấy tất cả Role trong hệ thống:**
   ```sql
   SELECT RoleID, Name, Description FROM dbo.Roles ORDER BY Name;
   ```
4. **Cập nhật vai trò bằng Transaction trong `AddAsync` & `UpdateAsync`:**
   - Trong `AddAsync`: Thực hiện `INSERT INTO Employees` lấy `EmployeeId`, sau đó lặp qua danh sách `roleIds` để `INSERT INTO EmployeeRoles (EmployeeId, RoleId)`.
   - Trong `UpdateAsync`: Thực hiện `UPDATE Employees`, sau đó xóa quyền cũ `DELETE FROM EmployeeRoles WHERE EmployeeId = @id`, và `INSERT INTO EmployeeRoles` cho các role mới.
5. **Cập nhật `ListAsync`:**
   - Sử dụng `LEFT JOIN dbo.EmployeeRoles er ON er.EmployeeId = e.EmployeeId LEFT JOIN dbo.Roles r ON r.RoleID = er.RoleId` kết hợp `STRING_AGG(r.Name, ', ') AS RolesSummary` để hiển thị trên bảng quản lý.

---

### 4. Tầng Nghiệp Vụ (`SLib23T1080015.BusinessLayer`)

Cập nhật `EmployeeService.cs`:

1. **`AuthenticateAsync(string email, string password)`**:
   - Thẩm định email, password, và trạng thái `IsWorking`.
   - Trả về đối tượng `Employee`.
2. **`GetRolesAsync(int employeeId)`**:
   - Gọi `repository.GetRolesByEmployeeIdAsync(employeeId)`.
   - Đảm bảo nếu nhân viên chưa được gán role nào trong DB thì mặc định trả về `List<string> { WebUserRoles.Employee }`.
3. **`CreateEmployeeAsync(EmployeeEditDto dto)`**:
   - Kiểm tra trùng email, mật khẩu hợp lệ.
   - Nếu `dto.SelectedRoleIds` trống, tự động gán role `EMPLOYEE` mặc định.
   - Gọi `repository.AddAsync(employee, dto.SelectedRoleIds)`.
4. **`UpdateEmployeeAsync(EmployeeEditDto dto)`**:
   - Cập nhật thông tin nhân viên và danh sách role `dto.SelectedRoleIds`.
5. **`GetAllRolesAsync()` & `GetRoleIdsByEmployeeIdAsync(int employeeId)`**:
   - Cung cấp dữ liệu để Controller nạp danh sách role cho form tạo/sửa.

---

### 5. Tầng Giao Diện & Điều Khiển (`SLib23T1080015.WebApp`)

#### 5.1. Tái Cấu Trúc `AccountController.cs`:
- **`Login` (POST):**
  ```csharp
  var employee = await service.AuthenticateAsync(data.Email, data.Password);
  var roles = await service.GetRolesAsync(employee.EmployeeId);

  var userData = new WebUserData
  {
      UserId = employee.EmployeeId.ToString(),
      UserName = employee.Email,
      DisplayName = $"{employee.LastName} {employee.FirstName}".Trim(),
      Email = employee.Email,
      Roles = roles.ToList()
  };

  await HttpContext.SignInAsync(
      CookieAuthenticationDefaults.AuthenticationScheme,
      userData.CreatePrincipal(),
      new AuthenticationProperties
      {
          IsPersistent = data.RememberMe,
          AllowRefresh = true,
          ExpiresUtc = data.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
      });

  if (!string.IsNullOrWhiteSpace(data.ReturnUrl) && Url.IsLocalUrl(data.ReturnUrl))
      return LocalRedirect(data.ReturnUrl);

  return RedirectToAction("Index", "Home");
  ```
- **`Profile` & `ChangePassword`:**
  - Dùng `int.Parse(User.GetUserData()?.UserId!)` thay vì đọc thô từ ClaimTypes.
- **`AccessDenied` (GET):**
  - Giữ `[AllowAnonymous]` để hiển thị trang khi bị 403 Forbidden.

#### 5.2. Phân Quyền Trong `EmployeeController.cs`:
- Chỉ cho phép `ADMIN` được quản lý nhân sự:
  ```csharp
  [Authorize(Roles = WebUserRoles.Administrator)]
  public class EmployeeController(EmployeeService service) : Controller
  ```
- Trong `Create` (GET) & `Edit` (GET):
  - Nạp danh sách tất cả các Role: `ViewBag.AllRoles = await service.GetAllRolesAsync();`.
  - Trong `Edit` (GET): Nạp sẵn các Role đang có của nhân viên: `dto.SelectedRoleIds = (await service.GetRoleIdsByEmployeeIdAsync(id)).ToList();`.

#### 5.3. Điều Hướng & Hiển Thị Theo Quyền Trên Giao Diện:
1. **Sidebar (`Views/Shared/_PartialSideBar.cshtml`):**
   - Ẩn menu "Quản lý nhân viên" đối với nhân viên thường:
     ```razor
     @if (User.IsInRole(WebUserRoles.Administrator))
     {
         <li class="nav-item">
             <a asp-controller="Employee" asp-action="Index" class="nav-link @(IsActive("Employee") ? "active" : "")">
                 <i class="nav-icon bi bi-person-workspace"></i>
                 <p>Quản lý nhân viên</p>
             </a>
         </li>
     }
     ```
2. **Header (`Views/Shared/_PartialHeader.cshtml`):**
   - Hiển thị vai trò của nhân viên đang đăng nhập:
     ```razor
     <span class="d-none d-md-inline">@User.Identity?.Name</span>
     @if (User.IsInRole(WebUserRoles.Administrator))
     {
         <span class="badge bg-danger ms-1">Admin</span>
     }
     else
     {
         <span class="badge bg-secondary ms-1">Thủ thư</span>
     }
     ```
3. **Form Thêm/Sửa Nhân Viên (`Views/Employee/Edit.cshtml`):**
   - Bổ sung nhóm Checkbox để Admin chọn quyền (`ADMIN`, `EMPLOYEE`) cho nhân viên.

---

## III. Kế Hoạch Triển Khai Theo Thứ Tự Thực Hiện (Checklist)

- [x] **Bước 1 (Models & DTOs)**:
  - [x] Tạo `SLib23T1080015.Models/Entities/Role.cs`.
  - [x] Tạo `SLib23T1080015.Models/Entities/EmployeeRole.cs`.
  - [x] Cập nhật `EmployeeListDto` (thêm `RolesSummary`) và `EmployeeEditDto` (thêm `SelectedRoleIds`).
- [x] **Bước 2 (Security Models)**:
  - [x] Cập nhật `WebUserRoles` trong `WebSecurityModels.cs` thành `ADMIN` và `EMPLOYEE`.
  - [x] Cập nhật `WebUserData.Claims` map đầy đủ cả standard claims và custom claims.
- [x] **Bước 3 (DataLayer)**:
  - [x] Cập nhật interface `IEmployeeRepository.cs`.
  - [x] Triển khai các phương thức query role và transaction gán role trong `EmployeeRepository.cs`.
- [x] **Bước 4 (BusinessLayer)**:
  - [x] Cập nhật `EmployeeService.cs` (`AuthenticateAsync`, `GetRolesAsync`, `CreateEmployeeAsync`, `UpdateEmployeeAsync`, `GetAllRolesAsync`).
- [x] **Bước 5 (Controllers)**:
  - [x] Refactor `AccountController.cs` (gán claims qua `WebUserData.CreatePrincipal()`).
  - [x] Phân quyền `[Authorize(Roles = WebUserRoles.Administrator)]` cho `EmployeeController.cs`.
- [x] **Bước 6 (Views & UI)**:
  - [x] Cập nhật `_PartialSideBar.cshtml` ẩn/hiện menu nhân viên theo role Admin.
  - [x] Cập nhật `_PartialHeader.cshtml` hiển thị tên và badge role.
  - [x] Cập nhật `Views/Employee/Edit.cshtml` cho phép tích chọn vai trò.
  - [x] Hoàn thiện `Views/Account/AccessDenied.cshtml`.
- [ ] **Bước 7 (Kiểm Thử)**:
  - [ ] Đăng nhập tài khoản Admin: Kiểm tra truy cập được mọi chức năng, bao gồm Quản lý nhân viên.
  - [ ] Đăng nhập tài khoản Employee: Kiểm tra không thấy menu Quản lý nhân viên; nếu cố tình gõ URL `/Employee` sẽ bị điều hướng sang trang `/Account/AccessDenied`.
  - [ ] Kiểm tra thêm/sửa nhân viên và gán quyền thành công.
