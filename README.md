# SLib23T1080015 - Hệ thống quản lý thư viện

Ứng dụng web quản lý thư viện, làm trong môn Lập trình Web. Nhân viên đăng nhập để quản lý sách, bạn đọc và việc mượn - trả sách.

## Công nghệ

- .NET 8, ASP.NET Core MVC
- SQL Server
- Dapper

## Cấu trúc solution

| Project                               | Vai trò                                       |
| ------------------------------------- | --------------------------------------------- |
| `SLib23T1080015.Models`               | Entity, DTO, Input Models, hằng số dùng chung |
| `SLib23T1080015.DataLayer.Interfaces` | Khai báo các phép xử lý dữ liệu (contract)    |
| `SLib23T1080015.DataLayer.SQLServer`  | Cài đặt các phép xử lý dữ liệu bằng Dapper    |
| `SLib23T1080015.BusinessLayer`        | Tầng nghiệp vụ                                |
| `SLib23T1080015.WebApp`               | Ứng dụng web (Controller, View)               |

Quy tắc phụ thuộc: `WebApp` chỉ giao tiếp với `BusinessLayer`; `BusinessLayer` và `DataLayer.SQLServer` dùng `Models` và `DataLayer.Interfaces`; `Models` không phụ thuộc project nào.

## Yêu cầu cài đặt

- .NET SDK 8.0
- SQL Server (bản Express hoặc Developer đều được)
- Visual Studio 2022 hoặc VS Code

## Hướng dẫn chạy

### 1. Tạo cơ sở dữ liệu

Mở file script `QLThuVien.sql` bằng SQL Server Management Studio và chạy. Script tạo cơ sở dữ liệu `LibraryManagementDB` cùng các bảng.

### 2. Tạo file cấu hình

Các file cấu hình chứa thông tin kết nối không được đưa lên Git. Trong thư mục `SLib23T1080015.WebApp`:

1. Sao chép `appsettings.example.json` thành `appsettings.json`.
2. Mở `appsettings.json` và sửa chuỗi kết nối cho đúng với máy của bạn:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=TEN_MAY_CHU;Database=LibraryManagementDB;User Id=TEN_DANG_NHAP;Password=MAT_KHAU;TrustServerCertificate=True"
}
```

Nếu dùng Windows Authentication, thay phần đăng nhập bằng `Trusted_Connection=True;`.

### 3. Chạy ứng dụng

Mở solution `SLib23T1080015.sln` trong Visual Studio, đặt `SLib23T1080015.WebApp` làm startup project và nhấn F5. Hoặc chạy dòng lệnh:

```
cd SLib23T1080015.WebApp
dotnet run
```

## Ghi chú

- Không đưa `appsettings.json`, `appsettings.Development.json` và mật khẩu lên Git (đã khai báo trong `.gitignore`).
- Trạng thái xóa của các bảng danh mục dùng xóa mềm bằng cột `IsActive`.

## Tình trạng

Dự án đang trong quá trình phát triển.
