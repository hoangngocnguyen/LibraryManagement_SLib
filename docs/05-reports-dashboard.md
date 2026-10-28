# Đặc Tả Kỹ Thuật & Kế Hoạch Triển Khai: Phân Hệ Báo Cáo, Thống Kê & Dashboard

> **Mục tiêu module:** Cung cấp Dashboard tổng quan trực quan cho thủ thư ngay khi đăng nhập (số liệu sách, độc giả, sách đang mượn, sách quá hạn) và các báo cáo thống kê chuyên sâu hỗ trợ kiểm kê kho và đánh giá tần suất đọc sách.

---

## 1. Nghiệp Vụ & Chỉ Số Đo Lường (Key Metrics)

### 1.1. Các chỉ số Dashboard chính (KPI Cards)
1. **Tổng số đầu sách & Tổng bản sao**: Tổng số cuốn sách vật lý hiện có trong thư viện.
2. **Tổng độc giả đang hoạt động**: Số độc giả có trạng thái `Active`.
3. **Số sách đang cho mượn**: Số `LoanItems` có `ItemStatus == 'Borrowed'`.
4. **Số sách đang bị quá hạn (Overdue Alert)**: Số `LoanItems` có `ItemStatus == 'Borrowed'` và `DueAt < Today`.

### 1.2. Các biểu đồ & Báo cáo chi tiết
- **Biểu đồ mượn/trả theo tháng** (12 tháng gần nhất).
- **Top 10 đầu sách được mượn nhiều nhất** (Most Borrowed Books).
- **Top 10 độc giả tích cực nhất** (mượn nhiều sách nhất).
- **Báo cáo danh sách sách quá hạn kèm số ngày trễ hạn**: Xuất dữ liệu / hiển thị để thủ thư liên hệ nhắc nhở độc giả.
- **Báo cáo tình trạng sách vật lý** (Tỷ lệ sách New, Good, Fair, Damaged, Lost).

---

## 2. Thiết Kế DTOs & Models (`SLib23T1080015.Models`)

Tạo các class trong `SLib23T1080015.Models/DTOs`:

### 2.1. `DashboardSummaryDto.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class DashboardSummaryDto
    {
        public int TotalBooks { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int OnLoanCopies { get; set; }
        public int TotalActiveMembers { get; set; }
        public int ActiveLoansCount { get; set; }
        public int OverdueLoansCount { get; set; }
        public int TodayBorrowedCount { get; set; }
        public int TodayReturnedCount { get; set; }
    }
}
```

### 2.2. `TopBorrowedBookDto.cs` & `TopMemberDto.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class TopBorrowedBookDto
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public int BorrowCount { get; set; }
    }

    public class TopMemberDto
    {
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Organization { get; set; }
        public int TotalLoans { get; set; }
    }

    public class MonthlyLoanStatDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int BorrowCount { get; set; }
        public int ReturnCount { get; set; }
    }
}
```

### 2.3. `OverdueReportItemDto.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class OverdueReportItemDto
    {
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string? MemberPhone { get; set; }
        public string? MemberEmail { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public int OverdueDays => (DateTime.Today - DueAt.Date).Days;
    }
}
```

---

## 3. Thiết Kế Data Layer (`DataLayer.Interfaces` & `DataLayer.SQLServer`)

### 3.1. Interface: `IReportRepository.cs`
```csharp
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface IReportRepository
    {
        Task<DashboardSummaryDto> GetDashboardSummaryAsync();
        Task<IList<MonthlyLoanStatDto>> GetMonthlyLoanStatsAsync(int year);
        Task<IList<TopBorrowedBookDto>> GetTopBorrowedBooksAsync(int topCount);
        Task<IList<TopMemberDto>> GetTopMembersAsync(int topCount);
        Task<IList<OverdueReportItemDto>> GetOverdueReportAsync();
    }
}
```

---

## 4. Thiết Kế Business Layer (`SLib23T1080015.BusinessLayer`)

Tạo `ReportService.cs`:
- Tổng hợp số liệu và cung cấp cho Controller.
- Format định dạng biểu đồ cho thư viện Chart.js ở giao diện.

---

## 5. Thiết Kế Web App (`SLib23T1080015.WebApp`)

### 5.1. Routes & Controller: `HomeController.cs` hoặc `ReportController.cs`

| Method | URL | Chức năng | View / Kết quả |
| :--- | :--- | :--- | :--- |
| `GET` | `/` hoặc `/Home/Index` | Trang chủ Dashboard | `Views/Home/Index.cshtml` |
| `GET` | `/Report/Overdue` | Báo cáo danh sách quá hạn | `Views/Report/Overdue.cshtml` |
| `GET` | `/Report/TopBooks` | Báo cáo sách đọc nhiều | `Views/Report/TopBooks.cshtml` |
| `GET` | `/Report/MonthlyChartData` | API trả JSON dữ liệu vẽ Chart | JSON data |

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

Khi bạn muốn triển khai module này, hãy tag file này và yêu cầu triển khai theo các bước sau:

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo `DashboardSummaryDto.cs`, `TopBorrowedBookDto.cs`, `TopMemberDto.cs`, `OverdueReportItemDto.cs`.
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Tạo interface `IReportRepository.cs`.
  - [ ] Cài đặt `ReportRepository.cs` với các câu query aggregate (COUNT, GROUP BY) trong `DataLayer.SQLServer`.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `ReportService.cs`.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Controller)**:
  - [ ] Cập nhật `HomeController.cs` nạp Dashboard summary và top stats.
  - [ ] Tạo `ReportController.cs` cho các trang báo cáo chi tiết.
- [ ] **Bước 5 (WebApp - Views & Charts)**:
  - [ ] Cập nhật `Views/Home/Index.cshtml` với 4 thẻ KPI thống kê nổi bật + Biểu đồ Chart.js mượn/trả theo tháng.
  - [ ] Xây dựng View `Views/Report/Overdue.cshtml` bảng danh sách quá hạn có nút gọi điện/gửi email.
- [ ] **Bước 6 (Kiểm thử)**:
  - [ ] Kiểm tra số liệu thống kê khớp chính xác với dữ liệu thực tế trong CSDL.

