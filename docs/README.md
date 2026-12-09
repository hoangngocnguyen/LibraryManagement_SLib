# SLib23T1080015 - Tài Liệu Phân Tích & Kế Hoạch Triển Khai

Thư mục `docs/` chứa toàn bộ tài liệu đặc tả nghiệp vụ, kiến trúc kỹ thuật và kế hoạch triển khai từng bước cho dự án Quản lý Thư viện **SLib23T1080015**.

---

## 📌 Cách Sử Dụng Khi Làm Việc Với AI

Mỗi file trong thư mục này được thiết kế độc lập theo từng module nhưng tuân thủ nghiêm ngặt chuẩn kiến trúc N-Tier của dự án. 

Khi bạn muốn triển khai bất kỳ tính năng nào:
1. **Tag file tương ứng vào câu lệnh prompt**, ví dụ:
   - `@docs/03-loan-return-management.md Hãy triển khai toàn bộ module Mượn - Trả sách theo file đặc tả này.`
   - `@docs/01-book-management.md Hãy triển khai bước 2 (DataLayer) và bước 3 (BusinessLayer).`
   - `@docs/03-loan-return-management.md Hãy dựng giao diện mượn sách bước 4 cho WebApp.`
2. AI sẽ đọc trực tiếp spec (Entity, DTO, Repository Interface, Dapper SQL, Service validation/logic, Controller & View) và tiến hành code chính xác 100% theo thiết kế, không tự ý suy diễn sai lệch kiến trúc.

---

## 🗺️ Bản Đồ Các Module & Lộ Trình Triển Khai (Roadmap)

| Thứ tự | Module | File Tài Liệu | Trạng thái | Nội dung chính |
| :---: | :--- | :--- | :---: | :--- |
| **00** | **Kiến trúc & Danh mục nền** | `README.md` (gốc) | Hoàn thành | Author, Category, Language, Location, MemberType, Publisher |
| **01** | **Quản lý Sách & Bản sao** | [`01-book-management.md`](./01-book-management.md) | Chờ triển khai | Đầu sách (Book), Tác giả N-N, Thể loại N-N, Cuốn sách vật lý (BookCopy), Quản lý mã vạch Barcode |
| **02** | **Quản lý Độc giả** | [`02-member-management.md`](./02-member-management.md) | Chờ triển khai | Hồ sơ bạn đọc (Member), Thẻ thư viện, Phân loại độc giả, Trạng thái thẻ (Active, Suspended, Expired, Closed) |
| **03** | **Quản lý Mượn - Trả sách** | [`03-loan-return-management.md`](./03-loan-return-management.md) | **Trọng tâm** | Lập phiếu mượn (Loan & LoanItem), Kiểm tra hạn mức, Trả sách, Ghi nhận hỏng/mất, Tính toán quá hạn |
| **04** | **Nhân viên & Xác thực** | [`04-employee-auth.md`](./04-employee-auth.md) | Chờ triển khai | Hồ sơ nhân viên (Employee), Đăng nhập, Quản lý tài khoản, Đổi mật khẩu, Phân quyền thao tác |
| **05** | **Báo cáo & Thống kê** | [`05-reports-dashboard.md`](./05-reports-dashboard.md) | Chờ triển khai | Dashboard tổng quan, Thống kê mượn/trả, Danh sách sách quá hạn, Sách mượn nhiều nhất, Tồn kho |

---

## 🧭 Bản đồ giao diện Web

- [Controller, View và các luồng AJAX](./08-controller-view-map.md)

## 🏗️ Quy Chuẩn Kiến Trúc & Code Conventions

Dự án áp dụng kiến trúc tách lớp phân định trách nhiệm rõ ràng (Separation of Concerns):

```
SLib23T1080015.WebApp
       │  (Chỉ giao tiếp thông qua Service)
       ▼
SLib23T1080015.BusinessLayer
       │  (Chứa toàn bộ nghiệp vụ, validation, transaction)
       ▼
SLib23T1080015.DataLayer.Interfaces ◄─── SLib23T1080015.DataLayer.SQLServer
       │                                     (Cài đặt bằng Dapper & ADO.NET)
       ▼
SLib23T1080015.Models (Entities, DTOs, SearchCriteria, Constants)
```

### 1. Quy tắc Tầng Dữ liệu (`DataLayer.SQLServer` + Dapper)
- Mọi câu lệnh SQL đều sử dụng parameterized query (`@param`) để ngăn ngừa SQL Injection.
- Phương thức bất đồng bộ `async/await` (`QueryAsync`, `ExecuteAsync`, `ExecuteScalarAsync`).
- Xử lý các thao tác liên bảng (ví dụ tạo phiếu mượn + nhiều dòng chi tiết + cập nhật trạng thái bản sao sách) **bắt buộc dùng `IDbTransaction`** trong `DataLayer` hoặc thông qua Unit of Work / Service orchestration.
- Xóa mềm: Những bảng có cờ `IsActive` (như Books, MemberTypes) khi xoá sẽ cập nhật `IsActive = 0`. Những bản ghi đã phát sinh giao dịch lịch sử không được xóa cứng (`DELETE`).

### 2. Quy tắc Tầng Nghiệp vụ (`BusinessLayer`)
- Kiểm tra toàn vẹn dữ liệu trước khi gọi DataLayer (trim khoảng trắng, regex, ràng buộc độ dài, kiểm tra ngày tháng, kiểm tra logic nghiệp vụ).
- Nếu dữ liệu không hợp lệ hoặc vi phạm nghiệp vụ: ném `ArgumentException`, `InvalidOperationException` kèm thông báo tiếng Việt rõ ràng, thân thiện với người dùng.
- Sử dụng các hằng số từ `SLib23T1080015.Models.Constants.DatabaseConstant`.

### 3. Quy tắc Tầng Giao diện (`WebApp`)
- Controller hứng ngoại lệ nghiệp vụ và trả về thông báo lỗi qua `ModelState` hoặc `TempData["ErrorMessage"]`.
- Hỗ trợ cả thao tác dạng form submit truyền thống (Render View) và gọi AJAX trả về JSON (phù hợp cho các thao tác quét barcode, tra cứu độc giả tức thì).
- Giao diện đồng bộ với Bootstrap 5, FontAwesome icon và bố cục responsive.

---

## ⚙️ Cấu Trúc Mỗi File Đặc Tả (`.md`)

Mỗi tài liệu kỹ thuật trong thư mục này đều tuân theo mẫu chuẩn gồm 6 phần:
1. **Tổng quan & Nghiệp vụ (Business Rules & Flow)**: Trình bày quy trình nghiệp vụ thực tế, ràng buộc logic, trạng thái (State Diagram).
2. **Thiết kế DTOs & Models (`Models`)**: Chi tiết các class DTO mượn/trả, DTO hiển thị danh sách, ViewModel tìm kiếm và phân trang.
3. **Thiết kế Data Layer (`Interfaces` & `SQLServer`)**: Các phương thức Repository cần bổ sung, kèm code SQL Dapper mẫu.
4. **Thiết kế Business Layer (`BusinessLayer`)**: Đặc tả các phương thức xử lý nghiệp vụ, các validation rules, các case ném Exception.
5. **Thiết kế Web App (`WebApp`)**: Thiết kế Controllers, ViewModels, danh sách routes, layout và kịch bản tương tác (UI/UX).
6. **Kế hoạch triển khai (Step-by-step Implementation Checklist)**: Danh sách các công việc cụ thể được phân chia theo từng bước từ dưới lên trên (Models -> DataLayer -> BusinessLayer -> WebApp).

