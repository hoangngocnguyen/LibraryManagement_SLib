# Đặc Tả Kỹ Thuật & Kế Hoạch Triển Khai: Phân Hệ Mượn - Trả Sách (Loan & Return)

> **Mục tiêu module:** Quản lý quy trình lưu thông sách tại quầy thư viện bao gồm: Lập phiếu mượn nhiều cuốn sách, tra cứu tình trạng mượn của độc giả, nhận trả sách theo từng cuốn hoặc theo phiếu, ghi nhận mất/hỏng sách, và tính toán số ngày quá hạn.

---

## 1. Nghiệp Vụ & Quy Trình Xử Lý (Business Logic & Workflow)

### 1.1. Các trạng thái dữ liệu (State Transitions)

- **`Loans.LoanStatus`**:
  - `Active`: Phiếu mượn đang có hiệu lực, còn ít nhất một cuốn sách chưa trả.
  - `Completed`: Tất cả các cuốn sách trong phiếu đã được trả (`Returned`) hoặc ghi nhận mất (`Lost`).
  - `Cancelled`: Phiếu mượn bị hủy (chỉ khi chưa xuất sách hoặc hủy do nhầm lẫn).
- **`LoanItems.ItemStatus`**:
  - `Borrowed`: Đang mượn, chưa trả.
  - `Returned`: Đã trả sách về thư viện.
  - `Lost`: Đã xác nhận làm mất sách.
- **`BookCopies.CopyStatus`**:
  - Khi sách sẵn sàng: `Available`.
  - Khi cho mượn: Chuyển sang `OnLoan`.
  - Khi trả sách lành lặn: Chuyển lại về `Available`.
  - Khi trả sách hư hỏng nặng: Chuyển về `Withdrawn` hoặc giữ `Available` với `CopyCondition = Damaged`.
  - Khi báo mất: Chuyển sang `Lost`.

```mermaid
stateDiagram-v2
    [*] --> Available : Nhập kho
    Available --> OnLoan : Mượn sách (Loan Created)
    OnLoan --> Available : Trả sách nguyên vẹn (Returned)
    OnLoan --> Available : Trả sách cũ/sờn (Condition hạ bậc)
    OnLoan --> Withdrawn : Trả sách rách nát (Condition Damaged)
    OnLoan --> Lost : Báo mất sách (Lost)
```

### 1.2. Quy tắc nghiệp vụ khi Mượn Sách (Borrowing Rules)

1. **Kiểm tra Bạn Đọc (Member Validation)**:
   - Thẻ bạn đọc phải tồn tại trong CSDL.
   - Trạng thái thẻ: `MemberStatus == DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE`. Nếu `Suspended`, `Expired`, `Closed` -> Từ chối cho mượn.
   - Thẻ còn hạn sử dụng: Nếu `ExpiredAt.HasValue`, `ExpiredAt >= DateTime.Today`.
   - Không được có sách mượn đang bị **quá hạn** (`ItemStatus == 'Borrowed'` và `DueAt < DateTime.Today`).
   - Kiểm tra hạn mức mượn tối đa (`MaxActiveLoans` từ `MemberType`):
     $$\text{Số sách đang mượn hiện tại} + \text{Số sách muốn mượn mới} \le \text{MaxActiveLoans}$$
2. **Kiểm tra Bản Sao Sách (BookCopy Validation)**:
   - Bản sao phải tồn tại và đang ở trạng thái `CopyStatus == DatabaseConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE`.
   - Tình trạng vật lý không được là `Damaged` (không cho mượn sách hỏng nặng).
   - Trong một phiếu mượn không được chọn trùng một `BookCopyId`.
3. **Tính toán Hạn Trả (Due Date Calculation)**:
   - Hạn trả mặc định của mỗi cuốn sách:
     $$\text{DueAt} = \text{BorrowedAt} + \text{MemberType.LoanPeriodDays (ngày)}$$
4. **Sinh Mã Phiếu Mượn Tự Động (LoanCode Generation)**:
   - Quy tắc sinh: `PM-{yyyyMMdd}-{Số thứ tự 4 số}` (Ví dụ: `PM-20261028-0001`).

### 1.3. Quy tắc nghiệp vụ khi Trả Sách (Return Rules)

1. Có thể trả theo từng cuốn sách riêng lẻ (quét mã vạch Barcode) hoặc trả hàng loạt theo phiếu mượn (`LoanId`).
2. Khi trả một cuốn:
   - Cập nhật `LoanItems.ReturnedAt = DateTime.Now`.
   - Cập nhật `LoanItems.ItemStatus = DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED` (hoặc `LOST` nếu mất).
   - Ghi nhận `LoanItems.ReturnCondition` (New, Good, Fair, Damaged).
   - Cập nhật tương ứng vào `BookCopies`:
     - Trạng thái: `CopyStatus = (ItemStatus == Lost ? 'Lost' : 'Available')`.
     - Tình trạng: `CopyCondition = ReturnCondition`.
3. Cập nhật phiếu mượn cha (`Loans`):
   - Nếu tất cả các `LoanItems` của phiếu này đều có `ItemStatus != 'Borrowed'` -> Tự động chuyển `Loans.LoanStatus = DatabaseConstant.LOANS_LOANSTATUS_COMPLETED`.

---

## 2. Thiết Kế DTOs & Models (`SLib23T1080015.Models`)

Cần bổ sung các class trong thư mục `SLib23T1080015.Models/DTOs`:

### 2.1. `CreateLoanDto.cs` (Input tạo phiếu mượn)
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class CreateLoanDto
    {
        public int MemberId { get; set; }
        public int? EmployeeId { get; set; }
        public string? Notes { get; set; }
        public List<int> BookCopyIds { get; set; } = new();
    }
}
```

### 2.2. `ReturnBookItemDto.cs` (Input trả từng cuốn hoặc báo mất)
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class ReturnBookItemDto
    {
        public int LoanItemId { get; set; }
        public string ItemStatus { get; set; } = DatabaseConstant.LOANITEMS_ITEMSTATUS_RETURNED; // Returned hoặc Lost
        public string ReturnCondition { get; set; } = DatabaseConstant.LOANITEMS_RETURNCONDITION_GOOD;
        public string? Notes { get; set; }
    }

    public class ReturnMultipleItemsDto
    {
        public List<ReturnBookItemDto> Items { get; set; } = new();
    }
}
```

### 2.3. `LoanDetailDto.cs` & `LoanListDto.cs` (Output hiển thị)
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class LoanListDto
    {
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string? MemberPhone { get; set; }
        public DateTime BorrowedAt { get; set; }
        public string LoanStatus { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int BorrowedItemsCount { get; set; }
        public bool HasOverdue { get; set; }
    }

    public class LoanItemDetailDto
    {
        public int LoanItemId { get; set; }
        public int BookCopyId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
        public string? ReturnCondition { get; set; }
        public string? Notes { get; set; }
        public bool IsOverdue => ItemStatus == DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED && DueAt < DateTime.Today;
        public int OverdueDays => IsOverdue ? (DateTime.Today - DueAt.Date).Days : 0;
    }

    public class LoanDetailDto : LoanListDto
    {
        public string? Notes { get; set; }
        public string? EmployeeName { get; set; }
        public List<LoanItemDetailDto> Items { get; set; } = new();
    }
}
```

### 2.4. `LoanSearchFilter.cs` (Tiêu chí tìm kiếm & phân trang)
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class LoanSearchFilter
    {
        public string? SearchKeyword { get; set; } // Mã phiếu, mã thẻ, tên độc giả
        public string? LoanStatus { get; set; }    // Active, Completed, All
        public bool? OnlyOverdue { get; set; }     // Chỉ lấy phiếu có sách quá hạn
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
```

---

## 3. Thiết Kế Data Layer (`DataLayer.Interfaces` & `DataLayer.SQLServer`)

### 3.1. Interface: `ILoanRepository.cs`
Tạo trong `SLib23T1080015.DataLayer.Interfaces/ILoanRepository.cs`:
```csharp
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface ILoanRepository
    {
        Task<(IList<LoanListDto> Items, int TotalCount)> SearchAsync(LoanSearchFilter filter);
        Task<LoanDetailDto?> GetDetailAsync(int loanId);
        Task<Loan?> GetByIdAsync(int loanId);
        Task<LoanItem?> GetItemByIdAsync(int loanItemId);
        Task<int> GetActiveLoanItemCountByMemberIdAsync(int memberId);
        Task<bool> HasOverdueItemsAsync(int memberId);
        
        // Thao tác nghiệp vụ dùng Transaction
        Task<int> CreateLoanAsync(Loan loan, List<LoanItem> items);
        Task<bool> ReturnItemAsync(int loanItemId, DateTime returnDate, string status, string returnCondition, string? notes);
        Task<bool> UpdateLoanStatusAsync(int loanId, string status);
        Task<LoanItemDetailDto?> FindActiveItemByBarcodeAsync(string barcode);
    }
}
```

### 3.2. Cài đặt Dapper: `LoanRepository.cs`
Tạo trong `SLib23T1080015.DataLayer.SQLServer/LoanRepository.cs`:
- Sử dụng `SqlConnection` kết hợp `IDbTransaction`.
- Phương thức `CreateLoanAsync`:
  1. Mở kết nối và bắt đầu Transaction.
  2. `INSERT INTO Loans (...) OUTPUT INSERTED.LoanId VALUES (...)`.
  3. Lặp qua danh sách `items`:
     - `INSERT INTO LoanItems (LoanId, BookCopyId, DueAt, ItemStatus, Notes) VALUES (...)`.
     - `UPDATE BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId = @BookCopyId`.
  4. Commit Transaction và trả về `LoanId`.
  5. Rollback nếu có bất kỳ ngoại lệ nào xảy ra.
- Phương thức `ReturnItemAsync`:
  1. Transaction:
     - `UPDATE LoanItems SET ReturnedAt = @returnDate, ItemStatus = @status, ReturnCondition = @returnCondition, Notes = @notes WHERE LoanItemId = @loanItemId`.
     - `UPDATE BookCopies SET CopyStatus = (CASE WHEN @status = 'Lost' THEN 'Lost' ELSE 'Available' END), CopyCondition = @returnCondition WHERE BookCopyId = (SELECT BookCopyId FROM LoanItems WHERE LoanItemId = @loanItemId)`.
     - Kiểm tra nếu mọi cuốn trong cùng `LoanId` đã trả -> cập nhật `Loans.LoanStatus = 'Completed'`.
  2. Commit.

---

## 4. Thiết Kế Business Layer (`SLib23T1080015.BusinessLayer`)

Tạo `SLib23T1080015.BusinessLayer/LoanService.cs`:

### 4.1. Các dependency cần inject:
- `ILoanRepository _loanRepository`
- `IMemberRepository _memberRepository` (hoặc MemberService)
- `IBookCopyRepository _bookCopyRepository`
- `IMemberTypeRepository _memberTypeRepository`

### 4.2. Các phương thức nghiệp vụ chính:

1. `Task<LoanEligibilityResult> CheckBorrowEligibilityAsync(int memberId)`:
   - Kiểm tra trạng thái thẻ (`Active`).
   - Kiểm tra hết hạn (`ExpiredAt`).
   - Kiểm tra sách quá hạn chưa trả (`HasOverdueItemsAsync`).
   - Trả về số lượng sách tối đa được mượn thêm: `AllowedLoanCount = MaxActiveLoans - CurrentActiveLoans`.
2. `Task<int> CreateLoanAsync(CreateLoanDto dto)`:
   - Gọi `CheckBorrowEligibilityAsync`. Nếu không hợp lệ -> ném `InvalidOperationException`.
   - Nếu `dto.BookCopyIds.Count > AllowedLoanCount` -> ném `ArgumentException("Vượt quá số lượng sách được phép mượn.")`.
   - Kiểm tra từng cuốn sách: phải tồn tại và `CopyStatus == 'Available'`.
   - Sinh `LoanCode` tự động.
   - Tính ngày `DueAt = DateTime.Today.AddDays(memberType.LoanPeriodDays)`.
   - Gọi `_loanRepository.CreateLoanAsync`.
3. `Task ReturnSingleItemAsync(ReturnBookItemDto dto)`:
   - Kiểm tra `loanItemId` tồn tại và đang ở trạng thái `Borrowed`.
   - Gọi `_loanRepository.ReturnItemAsync`.
4. `Task ReturnMultipleItemsAsync(ReturnMultipleItemsDto dto)`:
   - Lặp qua từng item và cập nhật trả.
5. `Task<LoanItemDetailDto?> QuickScanBarcodeForReturnAsync(string barcode)`:
   - Hỗ trợ nhân viên tra cứu nhanh sách cần trả khi quét mã vạch bằng máy quét.

---

## 5. Thiết Kế Web App (`SLib23T1080015.WebApp`)

### 5.1. Routes & Controllers
Tạo `BorrowingController.cs` và `ReturnsController.cs` (hoặc gom chung vào `LoanController.cs`):

| Method | URL | Chức năng | View / Kết quả |
| :--- | :--- | :--- | :--- |
| `GET` | `/Borrowing` | Danh sách phiếu mượn | `Borrowing/Index.cshtml` (Tìm kiếm, Lọc, Phân trang) |
| `GET` | `/Borrowing/Create` | Màn hình lập phiếu mượn | `Borrowing/Create.cshtml` |
| `POST` | `/Borrowing/Create` | Xử lý lưu phiếu mượn | Redirect về `Details` hoặc `Index` |
| `GET` | `/Borrowing/Details/{id}` | Xem chi tiết phiếu mượn | `Borrowing/Details.cshtml` |
| `GET` | `/Borrowing/CheckMember/{id}` | API JSON kiểm tra độc giả | Trả về thông tin thẻ, số sách được mượn, nợ quá hạn |
| `GET` | `/Borrowing/CheckBarcode/{code}` | API JSON kiểm tra sách | Trả về tên sách, trạng thái, vị trí kho |
| `GET` | `/Returns` | Màn hình trả sách nhanh | `Returns/Index.cshtml` (Quét Barcode hoặc chọn theo phiếu) |
| `POST` | `/Returns/Process` | Xử lý trả sách / ghi nhận mất | JSON `{ success: true, message: "..." }` |

### 5.2. UI/UX Yêu Cầu Cho Màn Hình Tạo Phiếu Mượn (`Borrowing/Create.cshtml`):
- **Bước 1: Chọn độc giả**: Ô tìm kiếm mã thẻ / họ tên có autocomplete. Khi chọn xong hiển thị card thông tin độc giả (ảnh, họ tên, loại độc giả, giới hạn mượn, cảnh báo quá hạn nếu có).
- **Bước 2: Quét sách mượn**: Ô nhập/quét Barcode bằng máy đọc mã vạch (sự kiện phím Enter). Sách được thêm vào bảng danh sách mượn tạm thời.
- Hiển thị danh sách các cuốn đã chọn kèm ngày dự kiến trả.
- Nút "Xác nhận tạo phiếu mượn" bị vô hiệu hóa nếu độc giả không đủ điều kiện.

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

Khi bạn muốn triển khai module này, hãy tag file này và yêu cầu triển khai theo các bước sau:

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/CreateLoanDto.cs`.
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/ReturnBookItemDto.cs`.
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/LoanDetailDto.cs` và `LoanListDto.cs`.
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/LoanSearchFilter.cs`.
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Khai báo `ILoanRepository.cs` trong `DataLayer.Interfaces`.
  - [ ] Cài đặt `LoanRepository.cs` trong `DataLayer.SQLServer` với đầy đủ Transaction cho tạo phiếu và trả sách.
  - [ ] Đăng ký DI cho `ILoanRepository` trong `SLib23T1080015.WebApp/Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `LoanService.cs` trong `SLib23T1080015.BusinessLayer`.
  - [ ] Viết validation kiểm tra điều kiện mượn của độc giả và tình trạng sách.
  - [ ] Đăng ký DI cho `LoanService` trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Controller & API)**:
  - [ ] Cập nhật `BorrowingController.cs` với các action `Index`, `Create`, `Details`, `CheckMember`, `CheckBarcode`.
  - [ ] Cập nhật `ReturnsController.cs` với các action xử lý trả sách và ghi nhận mất sách.
- [ ] **Bước 5 (WebApp - Views & UI)**:
  - [ ] Xây dựng giao diện danh sách phiếu mượn (`Views/Borrowing/Index.cshtml`).
  - [ ] Xây dựng giao diện lập phiếu mượn với quét barcode (`Views/Borrowing/Create.cshtml`).
  - [ ] Xây dựng giao diện chi tiết phiếu mượn (`Views/Borrowing/Details.cshtml`).
  - [ ] Xây dựng giao diện quầy trả sách (`Views/Returns/Index.cshtml`).
- [ ] **Bước 6 (Kiểm thử & Tích hợp)**:
  - [ ] Chạy luồng kiểm thử mượn sách thành công.
  - [ ] Chạy luồng kiểm thử từ chối khi thẻ hết hạn / quá số lượng.
  - [ ] Chạy luồng trả sách và kiểm tra chuyển trạng thái `Available` và `Completed`.

