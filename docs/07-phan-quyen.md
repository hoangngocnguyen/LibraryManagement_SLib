# **I. Tổng Quan Hiện Trạng & Vấn Đề Cần Giải Quyết**

## **1. Vấn đề Claim Mapping trong&#x20;**`WebSecurityModels.cs`

**Hiện trạng:**

- `WebUserData.Claims` chỉ add claim dạng `nameof(UserId)`, `nameof(DisplayName)`, `nameof(Email)`.
- Trong khi đó, các thành phần mặc định của ASP.NET Core MVC (như `User.Identity.Name`, `_PartialHeader.cshtml`, tag helper phân quyền) lại tìm các claim chuẩn là `ClaimTypes.Name`, `ClaimTypes.NameIdentifier`, `ClaimTypes.Email`.

**Giải pháp:**

Cần đồng bộ cả 2 loại claim để vừa dùng được `User.GetUserData()` của bạn, vừa tương thích 100% với các tính năng có sẵn của ASP.NET Core (`User.Identity.Name`, `User.IsInRole(...)`, `[Authorize(Roles = ...)]`).

## **2. Dữ liệu Vai trò (Roles)**

- Trong `WebSecurityModels.cs` đã định nghĩa 2 vai trò: `Administrator = "admin"` và `Employee = "employee"`.
- Bảng `dbo.Employees` và entity `Employee.cs` hiện tại chưa có trường `Role`. Cần quyết định cơ chế lưu trữ/xác định role (Chi tiết ở Phần II).

## **3.&#x20;**`AccountController.cs`**&#x20;chưa tận dụng WebSecurityModels**

- Action `Login` hiện đang tự tạo `ClaimsIdentity` thủ công, chưa gán Role, chưa dùng `WebUserData.CreatePrincipal()`.
- Action `Profile` và `ChangePassword` đang parse `NameIdentifier` thủ công thay vì dùng extension helper.

# **II. Kế Hoạch Triển Khai Chi Tiết Từng Bước**

## **1. Kiến trúc Authen & Authorize**

| 1. Data Layer         | 2. Business Layer      | 3. WebApp & UI      |
| --------------------- | ---------------------- | ------------------- |
| - Thêm Role vào Model | - Thẩm định đăng nhập  | - AccountController |
| - Sửa Repo GetByEmail | - Gán roles tương ứng  | - Gắn `[Authorize]` |
| - Lưu Role nhân viên  | - Cung cấp helper info | - Ẩn/Hiện Sidebar   |

## **2. Bước 1: Chuẩn hóa&#x20;**`WebSecurityModels.cs`**&#x20;(Claim Mapping 2 chiều)**

Trong getter `WebUserData.Claims`, bổ sung các `ClaimTypes` chuẩn:

- `new Claim(ClaimTypes.NameIdentifier, UserId ?? "")` và `new Claim(nameof(UserId), UserId ?? "")`.
- `new Claim(ClaimTypes.Name, DisplayName ?? UserName ?? "")` và `new Claim(nameof(DisplayName), DisplayName ?? "")`.
- `new Claim(ClaimTypes.Email, Email ?? "")` và `new Claim(nameof(Email), Email ?? "")`.

**Vòng lặp Roles:** `new Claim(ClaimTypes.Role, role)` (đã có).

Nhờ đó:

- Header hiển thị `@User.Identity?.Name` bình thường.
- Các Controller dùng `[Authorize(Roles = WebUserRoles.Administrator)]` kiểm tra quyền tức thì.
- Lấy dữ liệu nhanh ở mọi nơi bằng `User.GetUserData()`.

## **3. Bước 2: Thiết kế Quản lý Role cho Nhân viên (2 Phương án)**

Bạn có thể chọn 1 trong 2 phương án tùy theo yêu cầu của bài tập:

### **Phương án A (Khuyến nghị - Chuẩn bài bản): Bổ sung cột Role vào CSDL**

**Chạy lệnh SQL:**

```
ALTER TABLE dbo.Employees ADD Role NVARCHAR(50) NOT NULL CONSTRAINT DF_Employees_Role DEFAULT 'employee';

-- Cập nhật tài khoản quản trị đầu tiên
UPDATE dbo.Employees SET Role = 'admin' WHERE EmployeeId = 1;
```

**Cập nhật các thành phần:**

- `Employee.cs`: Thêm thuộc tính `public string Role { get; set; } = WebUserRoles.Employee;`.
- `EmployeeRepository.cs`: Thêm cột `Role` vào các câu query `SELECT`, `INSERT`, `UPDATE`.
- `EmployeeEditDto.cs`: Thêm chọn Role (Admin / Nhân viên) khi tạo/chỉnh sửa nhân viên.

### **Phương án B (Nhanh gọn - Không sửa CSDL): Phân quyền theo quy ước (Convention)**

Không cần sửa bảng SQL.

Trong code xác thực (`EmployeeService`):

- Tài khoản đầu tiên (`EmployeeId == 1`) hoặc email chứa chữ `admin@` -> Được gán role `WebUserRoles.Administrator`.
- Tất cả tài khoản khác -> Gán role `WebUserRoles.Employee`.

## **4. Bước 3: Cập nhật Business Layer (**`EmployeeService.cs`**)**

Cập nhật hàm `AuthenticateAsync(email, password)`:

\- Trả về thông tin `Employee` kèm danh sách Role (ví dụ: Admin cũng đồng thời có quyền Employee).

Thêm phương thức hỗ trợ `GetRolesAsync(Employee employee)`:

\- Trả về `List<string>` để nạp vào `WebUserData`.

## **5. Bước 4: Tái Cấu Trúc&#x20;**`AccountController.cs`

### **Action Login (POST)**

1. Thẩm định `ModelState`.
2. Gọi `await service.AuthenticateAsync(data.Email, data.Password)`.
3. Khởi tạo đối tượng `WebUserData`:

```
var userData = new WebUserData
{
    UserId = employee.EmployeeId.ToString(),
    UserName = employee.Email,
    DisplayName = $"{employee.LastName} {employee.FirstName}".Trim(),
    Email = employee.Email,
    Roles = await service.GetRolesAsync(employee)
};
```

4\. Thực hiện đăng nhập:

```
await HttpContext.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    userData.CreatePrincipal(),
    new AuthenticationProperties 
    { 
        IsPersistent = data.RememberMe, 
        AllowRefresh = true,
        ExpiresUtc = data.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
    });
```

5\. **Chuyển hướng:** Nếu có `ReturnUrl` an toàn (`Url.IsLocalUrl`) -> chuyển về `ReturnUrl`; ngược lại về `Home/Index`.

### **Action Logout (POST)**

- Gọi `await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);`.
- Chuyển hướng về `/Account/Login`.

### **Action Profile & ChangePassword**

\- Dùng `User.GetUserData()?.UserId` để lấy ID nhân viên đăng nhập thay vì parse string thủ công.

### **Action AccessDenied (GET)**

\- Giữ nguyên `[AllowAnonymous]` để hiển thị giao diện khi bị 403 Forbidden.

## **6. Bước 5: Áp Dụng Phân Quyền (**`[Authorize]`**) Lên Toàn Ứng Dụng**

### **Chức năng chỉ dành riêng cho Quản trị viên (Admin)**

\- `EmployeeController.cs`: Đặt `[Authorize(Roles = WebUserRoles.Administrator)]` lên toàn Controller (Chỉ Admin mới được xem danh sách, tạo, sửa, khóa nhân viên).

### **Chức năng dành cho cả Admin và Nhân viên (Employee)**

Các controller nghiệp vụ:

- `BookController`
- `CategoryController`
- `PublisherController`
- `AuthorController`
- `LanguageController`
- `LocationController`
- `MemberTypeController`
- `MemberController`
- `BorrowingController`
- `ReturnsController`

Mặc định đã có `FallbackPolicy = RequireAuthenticatedUser()` trong `Program.cs`, có thể bổ sung `[Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.Employee}")]` để chặt chẽ.

### **Các trang công khai (Không cần đăng nhập)**

Đảm bảo `[AllowAnonymous]` tại:

- `AccountController.Login`
- `AccountController.AccessDenied`

## **7. Bước 6: Tối Ưu Giao Diện Theo Quyền (UI Authorization)**

### **Sidebar (**`_PartialSideBar.cshtml`**)**

Menu **"Quản lý nhân viên"**: Bọc trong điều kiện:

```
@if (User.IsInRole(WebUserRoles.Administrator))
{
    <li class="nav-item">
        <a asp-controller="Employee" asp-action="Index" class="nav-link ...">
            <i class="nav-icon bi bi-person-workspace"></i>
            <p>Quản lý nhân viên</p>
        </a>
    </li>
}
```

Nhân viên thường đăng nhập vào sẽ không thấy mục Quản lý nhân viên trên menu.

### **Header (**`_PartialHeader.cshtml`**)**

Lấy tên hiển thị từ `User.GetUserData()?.DisplayName ?? User.Identity?.Name`.

Hiển thị badge vai trò bên cạnh tên:

```
@if (User.IsInRole(WebUserRoles.Administrator))
{
    <span class="badge bg-danger ms-1">Admin</span>
}
else
{
    <span class="badge bg-info ms-1">Thủ thư</span>
}
```

### **View&#x20;**`AccessDenied.cshtml`

Trang trí lại giao diện đẹp mắt, có:

- Icon cảnh báo.
- Thông báo rõ vai trò hiện tại không đủ quyền.
- Nút **"Quay lại trang chủ"**.


// Đăng nhập thành công
tạo thông tin của người dùng ghi trong "giấy chứng nhận" WebUserData.
DisplayName ' Quản trị hệ thống'
Role = list<string> {dùng constant WebUserRoles.Administrator, Employee...}



# Có cần role admin?, vì CSDL chưa lưu cột role.
# Nếu không lưu cột role sao mà quản lý ai là admin, employee, đăng nhập thì tính tài khoản là bảng nào.





tôi đã cập nhật lại trong [07-phan-quyen.md](file;file:///e%3A/HocTap/N4/HK1/LapTrinhWebUngDung/SLib23T1080015/docs/07-phan-quyen.md) , cái role thì vì là csdl chỉ có member là login nên cho là admininistraor và employee như tôi đã nói nha, triển khai đi