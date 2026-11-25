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
        public string? SearchKeyword { get; set; } // Mã phiếu, mã thẻ, tên độc giả, tên sách, ISBN
        public string? LoanStatus { get; set; }    // Active, Completed, All
        public bool? OnlyOverdue { get; set; }     // Chỉ lấy phiếu có sách quá hạn
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    /// <summary>
    /// DTO lịch sử lượt trả sách gần nhất (cho màn hình Returns/Index)
    /// </summary>
    public class RecentReturnDto
    {
        public int LoanItemId { get; set; }
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime ReturnedAt { get; set; }
        public string ItemStatus { get; set; } = string.Empty; // Returned hoặc Lost
        public string? ReturnCondition { get; set; }
        public string? Notes { get; set; }
        public bool WasOverdue => ReturnedAt.Date > DueAt.Date;
        public int OverdueDays => WasOverdue ? (ReturnedAt.Date - DueAt.Date).Days : 0;
    }

    /// <summary>
    /// DTO tra cứu bản sao sách khả dụng để chọn mượn
    /// </summary>
    public class AvailableBookCopyDto
    {
        public int BookCopyId { get; set; }
        public int BookId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? ISBN { get; set; }
        public string? AuthorsSummary { get; set; }
        public string? CoverImagePath { get; set; }
        public string? LocationName { get; set; }
        public string CopyCondition { get; set; } = string.Empty;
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

        // Tra cứu mở rộng phục vụ UI
        Task<IList<RecentReturnDto>> GetRecentReturnsAsync(int count = 20, string? searchKeyword = null);
        Task<IList<AvailableBookCopyDto>> SearchAvailableCopiesAsync(string? keyword, int limit = 20);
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

## 5. Thiết Kế Web App & Giao Diện UI/UX Chi Tiết (`SLib23T1080015.WebApp`)

Toàn bộ giao diện áp dụng chuẩn thiết kế hiện đại của hệ thống (AdminLTE v4-β3 & Bootstrap v5.3.1): Card flat không viền màu rực, bo góc chuẩn `rounded-3`, icon bên phải ô tìm kiếm, modal tập trung, và sử dụng thẻ lọc (Filter Chips) trực quan.

### 5.1. Bảng Routes & Controllers

| Controller | Method | URL | Mục đích nghiệp vụ | Kết quả / View |
| :--- | :--- | :--- | :--- | :--- |
| **`BorrowingController`** | `GET` | `/Borrowing` | Danh sách phiếu mượn (tìm kiếm, lọc, phân trang) | `Borrowing/Index.cshtml` |
| | `GET` | `/Borrowing/Create` | Giao diện lập phiếu mượn sách mới | `Borrowing/Create.cshtml` |
| | `POST` | `/Borrowing/Create` | Tiếp nhận và tạo phiếu mượn vào CSDL | Redirect sang `Details/{id}` |
| | `GET` | `/Borrowing/Details/{id}` | Xem chi tiết phiếu mượn & thực hiện trả sách từng cuốn/tất cả | `Borrowing/Details.cshtml` |
| | `POST` | `/Borrowing/ReturnItem` | Xử lý trả hoặc báo mất/hỏng cho 1 cuốn sách trong phiếu | Redirect `Details/{id}` hoặc JSON |
| | `POST` | `/Borrowing/ReturnAll` | Xử lý trả tất cả các cuốn sách còn lại của phiếu | Redirect `Details/{id}` hoặc JSON |
| | `GET` | `/Borrowing/SearchMembers` | API tìm kiếm độc giả theo từ khóa (Mã thẻ, Tên, SĐT) | JSON `[{ memberId, memberCode, fullName, ... }]` |
| | `GET` | `/Borrowing/CheckMember/{id}` | API kiểm tra độc giả (hạn mức, trạng thái thẻ, nợ quá hạn) | JSON `{ eligible, maxAllowed, activeCount, ... }` |
| | `GET` | `/Borrowing/SearchAvailableBooks` | API tìm kiếm sách có bản sao sẵn sàng cho mượn | JSON `[{ bookCopyId, barcode, title, ... }]` |
| | `GET` | `/Borrowing/CheckBarcode/{code}` | API kiểm tra nhanh mã vạch bản sao | JSON `{ valid, copy: {...}, error: "..." }` |
| **`ReturnsController`** | `GET` | `/Returns` | Quầy trả sách nhanh & tra cứu lịch sử mượn/trả | `Returns/Index.cshtml` |
| | `POST` | `/Returns/QuickReturn` | Xử lý quét Barcode trả nhanh tại quầy | JSON `{ success, message, returnItem: {...} }` |

---

### 5.2. Màn Hình Danh Sách Phiếu Mượn (`Borrowing/Index.cshtml`)

Giao diện quản lý toàn bộ các phiếu mượn sách trong thư viện, sắp xếp theo thời gian mới nhất, tối ưu cho thủ thư theo dõi tiến độ lưu thông sách.

#### A. Sơ đồ bố cục (Wireframe):
```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ Quản lý mượn sách                                                                      │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ [ Tìm mã phiếu, mã thẻ, họ tên, tên sách, ISBN... 🔍 ] [ Bộ lọc (1) ⚙️ ]  [ + Mượn sách ]│
├────────────────────────────────────────────────────────────────────────────────────────┤
│ Đang lọc: [Trạng thái: Đang mượn ✕] [Có sách quá hạn ✕]                  [Xóa tất cả]  │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ MÃ PHIẾU    │ ĐỘC GIẢ              │ NGÀY MƯỢN   │ SỐ SÁCH │ TRẠNG THÁI │ THAO TÁC     │
├─────────────┼──────────────────────┼─────────────┼─────────┼────────────┼──────────────┤
│ PM-20261124 │ [DG001] Nguyễn Văn A │ 20/11/2026  │ 2/3     │ 🔴 Quá hạn │ [Chi tiết 👁️]│
│ PM-20261120 │ [DG015] Trần Thị B   │ 18/11/2026  │ 1/1     │ 🟢 Đang mượn│ [Chi tiết 👁️]│
│ PM-20261110 │ [DG008] Lê Văn C     │ 10/11/2026  │ 0/2     │ ⚪ Hoàn tất │ [Chi tiết 👁️]│
├─────────────┴──────────────────────┴─────────────┴─────────┴────────────┴──────────────┤
│ Hiển thị 1 - 10 / 152 phiếu mượn                     [Hiển thị: 10] [ < 1 2 3 4 > ]    │
└────────────────────────────────────────────────────────────────────────────────────────┘
```

#### B. Các thành phần chính:
1. **Thanh Toolbar & Ô tìm kiếm đa năng:**
   - Input tìm kiếm kiểu dáng `input-group border rounded-3 bg-white`, icon `bi-search` đặt bên phải.
   - Hỗ trợ tìm kiếm linh hoạt: Mã phiếu mượn (`PM-xxx`), Mã thẻ độc giả (`DGxxx`), Họ tên bạn đọc, Nhan đề sách hoặc mã `ISBN`.
   - Nút **"Bộ lọc"** (kèm badge đếm số tiêu chí đang active): Mở Modal lọc nâng cao.
   - Nút **"+ Mượn sách"** (`btn-primary`): Đặt thẳng hàng ở góc phải, dẫn tới trang `/Borrowing/Create`.
2. **Modal Bộ Lọc Nâng Cao (`#loanFilterModal`):**
   - Lọc theo Trạng thái phiếu: Tất cả / Đang mượn (`Active`) / Đã hoàn tất (`Completed`).
   - Lọc sách quá hạn: Checkbox switch "Chỉ hiện phiếu có sách quá hạn".
   - Lọc khoảng thời gian mượn: Từ ngày (`FromDate`) - Đến ngày (`ToDate`).
   - Nút "Đặt lại" và "Áp dụng".
3. **Thẻ điều kiện lọc (Filter Chips):**
   - Khi có điều kiện tìm kiếm hoặc lọc nâng cao, xuất hiện dải chip: `Trạng thái: Đang mượn ✕`, `Chỉ phiếu có quá hạn ✕`, `Từ khóa: "Harry Potter" ✕`.
   - Nhấn `✕` để xóa từng điều kiện, hoặc nhấn "Xóa tất cả".
4. **Bảng dữ liệu danh sách:**
   - **Mã phiếu:** Hiển thị dạng link nổi bật (click chuyển sang trang chi tiết).
   - **Độc giả:** Mã thẻ (badge xám) + Họ tên in đậm + SĐT nhỏ bên dưới.
   - **Ngày mượn:** `dd/MM/yyyy HH:mm`.
   - **Số sách:** Hiển thị dạng `[Đang mượn] / [Tổng số]` (ví dụ: `2/3`).
   - **Trạng thái:**
     - 🔴 `Quá hạn`: Có ít nhất 1 cuốn trong phiếu bị quá hạn (ưu tiên cảnh báo cao nhất).
     - 🟢 `Đang mượn`: Tất cả sách trong phiếu chưa quá hạn.
     - ⚪ `Đã hoàn tất`: Đã trả hết sách hoặc đã xử lý báo mất.
   - **Nhân viên:** Tên nhân viên phụ trách lập phiếu.
   - **Thao tác:** Nút icon xem Chi tiết (`bi-eye`).

---

### 5.3. Màn Hình Tạo Phiếu Mượn Mới (`Borrowing/Create.cshtml`)

Giao diện 2 cột (Master-Detail) hiện đại, hỗ trợ linh hoạt cả **quét mã vạch (Barcode/QR Scanner)** và **nhập tay từ bàn phím**, kết hợp tra cứu qua modal.

#### A. Sơ đồ bố cục (Wireframe):
```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ < Quay lại danh sách | Lập phiếu mượn sách mới                                         │
├─────────────────────────────────────────┬──────────────────────────────────────────────┤
│ 👤 THÔNG TIN BẠN ĐỌC                    │ 📚 DANH SÁCH SÁCH MƯỢN                       │
│                                         │                                              │
│ [ Quét / gõ mã thẻ, tên, SĐT...     🔍 ] │ [ Quét barcode hoặc gõ mã (BC...)] [+ Thêm]  │
│ [Hoặc bấm Tra cứu bạn đọc 👥]            │ [Hoặc Tra cứu từ danh mục sách 🔍]           │
│ ─────────────────────────────────────── │ ──────────────────────────────────────────── │
│ 📇 THẺ BẠN ĐỌC:                         │ BÌA │ BARCODE │ NHAN ĐỀ SÁCH │ HẠN TRẢ  │XÓA│
│ • Họ tên: [DG0012] Nguyễn Văn A        │ ───┼─────────┼──────────────┼──────────┼───│
│ • Hạng thẻ: Sinh viên (Tối đa: 5 cuốn)  │ 📕  │ BC00101 │ Lập trình C# │14 ngày sau│ ✕ │
│ • Tình trạng thẻ: 🟢 Đang hoạt động     │ 📘  │ BC00892 │ Kỹ nghệ phần │14 ngày sau│ ✕ │
│ • Sách đang mượn: 2 cuốn                │ ──────────────────────────────────────────── │
│ • Hạn mức còn lại: 3 cuốn               │ Tổng số sách mượn lượt này: 2 cuốn           │
│                                         │ Hạn mức còn lại sau khi mượn: 1 cuốn         │
│ ⚠️ CẢNH BÁO RÀNG BUỘC (nếu có):         │ ──────────────────────────────────────────── │
│ (Không có nợ quá hạn - Đủ điều kiện)    │ Ghi chú mượn:                                │
│                                         │ [ Nhập ghi chú nếu có...                   ] │
│                                         │ ──────────────────────────────────────────── │
│                                         │ [ Hủy bỏ ]     [ Xác nhận tạo phiếu mượn 💾 ]│
└─────────────────────────────────────────┴──────────────────────────────────────────────┘
```

#### B. Quy trình tương tác (Interaction Flow):
1. **Bước 1: Chọn độc giả & Kiểm tra hợp lệ:**
   - Hỗ trợ cả **quét mã vạch thẻ bạn đọc** hoặc **gõ tay** mã thẻ (ví dụ `DG0001`), họ tên, số điện thoại. Bấm `Enter` hoặc click icon `🔍` để chọn.
   - Có thêm nút `Tra cứu bạn đọc` mở Modal danh sách độc giả để tìm kiếm và click chọn nếu không nhớ mã thẻ.
   - Sau khi chọn độc giả, hệ thống tự động gọi API `/Borrowing/CheckMember/{id}` để hiển thị:
     - Thẻ thông tin độc giả (ảnh, mã thẻ, họ tên, email, ngày hết hạn thẻ).
     - Hạn mức tối đa (`MaxActiveLoans`) và số sách hiện đang mượn.
     - Số cuốn tối đa được mượn thêm trong lượt này: `AllowedLoanCount = MaxActiveLoans - CurrentActiveLoans`.
   - **Ràng buộc nghiệp vụ hiển thị tức thì:**
     - ❌ Thẻ hết hạn hoặc bị tạm khóa (`Suspended`) -> Hiển thị thông báo màu đỏ, **khóa hoàn toàn** chức năng mượn.
     - ❌ Độc giả đang có sách quá hạn chưa trả -> Cảnh báo danh sách các cuốn đang quá hạn, **khóa chức năng mượn** cho đến khi trả sách quá hạn.
     - ❌ Đã mượn đủ số lượng tối đa -> Cảnh báo đã hết hạn mức mượn.
2. **Bước 2: Chọn sách mượn (Linh hoạt Quét mã, Gõ tay hoặc Tra cứu modal):**
   - **Phương thức 1 - Quét máy hoặc Gõ tay mã vạch:**
     - Ô nhập mã vạch hỗ trợ cả đầu đọc mã vạch (tự nhận `Enter`) và gõ tay mã bản sao (ví dụ gõ `BC00101` rồi bấm `Enter` hoặc nút `[+ Thêm]`).
     - Hệ thống gọi API `/Borrowing/CheckBarcode/{code}`:
       - Nếu hợp lệ (`CopyStatus == Available`): Tự động nạp vào bảng danh sách mượn.
       - Nếu đã có trong danh sách mượn hiện tại: Báo lỗi "Cuốn sách này đã được thêm vào phiếu".
       - Nếu sách đang mượn hoặc hỏng: Báo lỗi tình trạng tương ứng.
   - **Phương thức 2 - Tra cứu sách từ Modal (`#bookLookupModal`):**
     - Dành cho trường hợp sách mờ mã vạch hoặc thủ thư muốn tra cứu theo tên/tác giả/ISBN.
     - Tìm kiếm đầu sách, danh sách hiển thị các bản sao đang còn sẵn (`Available`) kèm mã vạch và vị trí kệ để bấm chọn đưa vào phiếu mượn.
3. **Bước 3: Bảng danh sách sách mượn tạm thời:**
   - Hiển thị từng cuốn: Bìa nhỏ, Mã vạch, Nhan đề, Vị trí kệ sách, Hạn trả dự kiến (`DueAt` = Hôm nay + `LoanPeriodDays` của loại độc giả).
   - Nút xóa `✕` cho phép gỡ từng cuốn ra khỏi danh sách mượn trước khi lưu.
   - Hiển thị thống kê số lượng sách chọn so với hạn mức cho phép.
4. **Bước 4: Xác nhận tạo phiếu mượn:**
   - Nút **"Xác nhận tạo phiếu mượn"** (`btn-primary`):
     - Tự động disabled nếu: Chưa chọn độc giả, hoặc chưa có cuốn sách nào trong danh sách, hoặc số sách chọn > hạn mức cho phép, hoặc độc giả vi phạm quy định mượn.
     - Khi nhấn tạo thành công: Điều hướng tới trang Chi tiết phiếu mượn (`Borrowing/Details/{id}`) kèm thông báo thành công và tùy chọn in phiếu.

---

### 5.4. Màn Hình Chi Tiết Phiếu Mượn & Xử Lý Trả Sách (`Borrowing/Details.cshtml`)

Màn hình trọng tâm để theo dõi chi tiết một giao dịch mượn, phục vụ thủ thư tiếp nhận trả sách theo từng cuốn (`LoanItem`) hoặc trả toàn bộ, đồng thời xử lý các tình huống phát sinh (báo mất, sách hư hỏng, quá hạn).

#### A. Sơ đồ bố cục (Wireframe):
```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ < Quay lại danh sách | Chi tiết phiếu mượn: PM-20261124-0005     [ In phiếu 🖨️ ]       │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ 📋 THÔNG TIN PHIẾU MƯỢN                                                                │
│ Mã phiếu: PM-20261124-0005  │ Độc giả: [DG0012] Nguyễn Văn A (0912.345.678)            │
│ Ngày mượn: 24/11/2026 09:30 │ Nhân viên lập: Trần Thủ Thư                              │
│ Trạng thái: 🟢 Đang mượn     │ Ghi chú: Mượn phục vụ nghiên cứu luận văn                │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ 📚 CÁC ĐẦU SÁCH MƯỢN (3 cuốn)                           [ 📥 Trả tất cả sách còn lại ] │
│ ────────────────────────────────────────────────────────────────────────────────────── │
│ BÌA │ MÃ VẠCH │ NHAN ĐỀ SÁCH   │ HẠN TRẢ    │ TRẠNG THÁI │ TÌNH TRẠNG KHI TRẢ │THAO TÁC│
│ ───┼─────────┼────────────────┼────────────┼────────────┼────────────────────┼────────│
│ 📕  │ BC00101 │ Lập trình C#   │ 08/12/2026 │ 🟢Đang mượn│ —                  │[Trả 📥]│
│ 📘  │ BC00892 │ Kỹ nghệ phần m.│ 08/12/2026 │ 🟢Đang mượn│ —                  │[Trả 📥]│
│ 📙  │ BC00345 │ Cấu trúc dữ li.│ 20/11/2026 │ 🔴Quá hạn4d│ —                  │[Trả 📥]│
├────────────────────────────────────────────────────────────────────────────────────────┤
│ 📜 LỊCH SỬ CÁC LƯỢT TRẢ SÁCH (Đã trả 1 / 3 cuốn)                                       │
│ ────────────────────────────────────────────────────────────────────────────────────── │
│ • 24/11/2026 14:15 - [BC00999] Cơ sở dữ liệu: Trả đúng hạn (Tình trạng: Tốt)          │
│   Ghi chú: Đã kiểm tra đầy đủ đĩa CD kèm theo. Nhân viên nhận: Trần Thủ Thư.           │
└────────────────────────────────────────────────────────────────────────────────────────┘
```

#### B. Các tính năng & Tương tác chi tiết:
1. **Theo dõi trạng thái từng cuốn sách (`LoanItem`):**
   - Với mỗi cuốn sách, hiển thị rõ:
     - **Hạn trả (`DueAt`):** Nếu quá hạn so với hiện tại, hiển thị badge đỏ nhấp nháy: `🔴 Quá hạn X ngày` (tự động tính: `(Hôm nay - DueAt).Days`).
     - **Trạng thái dòng:** `Đang mượn`, `Đã trả` (kèm ngày trả), `Đã mất` (badge đen cảnh báo).
2. **Nút "Trả sách" từng cuốn (`Return Single Item`):**
   - Mỗi dòng sách đang mượn có nút **"Trả sách"** (`btn-outline-primary btn-sm`).
   - Khi bấm, mở **Modal Xử Lý Trả Sách (`#returnItemModal`)**:
     - **Tùy chọn hành vi:**
       - ⚪ `Trả sách bình thường`: Nhận lại sách vào kho.
       - 🟡 `Sách bị hư hỏng`: Trả sách nhưng cập nhật tình trạng `Damaged` / `Fair` (tự động chuyển `BookCopies.CopyCondition`).
       - 🔴 `Báo mất sách`: Đánh dấu `ItemStatus = Lost`, bản sao chuyển sang trạng thái `Lost` để phục vụ quy trình bồi thường.
     - **Tình trạng khi trả (`ReturnCondition`):** Chọn `New` (Mới), `Good` (Tốt), `Fair` (Trung bình), `Damaged` (Hỏng).
     - **Ghi chú trả:** Nhập ghi chú cụ thể (ví dụ: "Rách bìa sau", "Mất đĩa kèm theo", "Đã nộp tiền đền sách 150.000đ").
     - Bấm "Xác nhận trả" -> Cập nhật CSDL và tải lại trang, hiển thị thông báo thành công.
3. **Nút "Trả tất cả sách còn lại" (`Return All Items`):**
   - Dành cho trường hợp độc giả mang trả đầy đủ toàn bộ số sách còn lại trong phiếu.
   - Mở modal xác nhận danh sách các cuốn sẽ trả, mặc định tình trạng `Good` (có thể điều chỉnh nhanh từng cuốn nếu có cuốn bị sờn/hỏng).
   - Khi hoàn tất trả toàn bộ sách, hệ thống tự động đổi trạng thái phiếu mượn sang `Completed` (Đã hoàn tất).
4. **Khu vực "Lịch sử các lượt trả sách" (Partial Returns Timeline):**
   - Vì một phiếu mượn có thể được độc giả đem trả làm nhiều đợt khác nhau (hôm nay trả 1 cuốn, tuần sau trả 2 cuốn còn lại).
   - Bảng lịch sử hiển thị rõ từng lần trả: Ngày giờ trả, Mã vạch & Nhan đề sách, Tình trạng nhận lại (`New`/`Good`/`Fair`/`Damaged`), Ghi chú và Nhân viên tiếp nhận.

---

### 5.5. Màn Hình Quầy Trả Sách Nhanh & Lịch Sử Trả Gần Nhất (`Returns/Index.cshtml`)

Màn hình chuyên biệt của tab **Quản lý trả sách** trên sidebar, dành cho thủ thư trực quầy tiếp nhận trả sách hàng ngày với tốc độ cao, hỗ trợ cả **quét mã vạch** và **gõ tay mã barcode**.

#### A. Sơ đồ bố cục (Wireframe):
```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│ Quầy tiếp nhận trả sách                                                                │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ ⚡ TIẾP NHẬN TRẢ SÁCH NHANH (QUICK RETURN STATION)                                     │
│ [ Quét mã vạch hoặc gõ mã barcode sách cần trả (BC...)... 📷 ]   [ 📥 Xác nhận trả ]   │
│                                                                                        │
│ 🟢 KẾT QUẢ VỪA XỬ LÝ:                                                                  │
│ Đã nhận trả cuốn: "Lập trình Web ASP.NET Core" [BC00234]                              │
│ Độc giả: [DG0005] Lê Văn C | Phiếu: PM-20261115-0002 | Trạng thái: Đúng hạn (Tốt)      │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ [ Tab 1: Lịch sử các lượt trả gần nhất (20) ]  [ Tab 2: Danh sách phiếu cần thu hồi ]  │
├────────────────────────────────────────────────────────────────────────────────────────┤
│ THỜI GIAN TRẢ  │ MÃ VẠCH │ NHAN ĐỀ SÁCH    │ ĐỘC GIẢ        │ TÌNH TRẠNG │ THAO TÁC    │
├────────────────┼─────────┼─────────────────┼────────────────┼────────────┼─────────────┤
│ 24/11 15:30    │ BC00234 │ Lập trình ASP   │ Lê Văn C       │ Tốt (Đúng) │ [Xem phiếu] │
│ 24/11 15:10    │ BC00561 │ Tiếng Anh B1    │ Trần Thị B     │ Tốt (Quá 2d)│ [Xem phiếu] │
│ 24/11 14:40    │ BC00902 │ Đắc Nhân Tâm    │ Hoàng Văn D    │ Báo mất 🔴 │ [Xem phiếu] │
├────────────────┴─────────┴─────────────────┴────────────────┴────────────┴─────────────┤
│ Hiển thị 20 lượt trả sách gần nhất                   [ Tìm kiếm lịch sử trả... 🔍 ]    │
└────────────────────────────────────────────────────────────────────────────────────────┘
```

#### B. Các tính năng chính:
1. **Trạm tiếp nhận trả sách nhanh:**
   - Ô nhập Barcode lớn ở trên cùng, tự động nhận tiêu điểm (focus) khi mở trang.
   - **Linh hoạt phương thức nhập:**
     - *Dùng máy quét:* Tít mã vạch trên gáy sách -> đầu đọc tự phát sự kiện `Enter` -> xử lý ngay lập tức.
     - *Nhập tay từ bàn phím:* Thủ thư gõ mã vạch (ví dụ `BC00234`) rồi nhấn phím `Enter` hoặc click nút `[ 📥 Xác nhận trả ]`.
   - Hệ thống tự tra cứu `LoanItem` đang ở trạng thái `Borrowed`:
     - Nếu sách đúng hạn: Tự động ghi nhận trả sách với tình trạng `Good`, hiển thị thông báo xanh kèm thông tin độc giả và tên sách.
     - Nếu sách bị quá hạn: Bật popup cảnh báo số ngày quá hạn để thủ thư nhắc nhở độc giả trước khi xác nhận.
     - Nếu mã vạch không có trong danh sách đang mượn: Hiển thị cảnh báo lỗi "Mã sách này hiện không có ai mượn hoặc đã được trả trước đó".
2. **Tab 1: Lịch sử các lượt trả sách gần nhất (Recent Returns Log):**
   - Danh sách 20 - 50 lượt trả sách vừa diễn ra trong ngày / ca trực gần nhất, sắp xếp theo thời gian mới nhất.
   - Giúp thủ thư kiểm tra đối soát ngay lập tức xem sách vừa quét/gõ đã được ghi nhận vào hệ thống chưa.
   - Hỗ trợ ô tìm kiếm trong lịch sử trả: theo Mã thẻ, Tên bạn đọc, Tên sách, Mã vạch, ISBN.
3. **Tab 2: Danh sách các phiếu mượn cần thu hồi sách:**
   - Liệt kê các phiếu mượn đang có sách chưa trả (`Active`), ưu tiên sắp xếp các phiếu có sách quá hạn lên đầu trang để thủ thư dễ đôn đốc bạn đọc.
   - Có phân trang và ô tìm kiếm đa năng (mã phiếu, mã thẻ, họ tên, tên sách, ISBN).
   - Mỗi hàng có nút bấm trực tiếp vào trang Chi tiết phiếu mượn (`/Borrowing/Details/{id}`).

---

### 5.6. Các Đề Xuất & Tối Ưu UX Giá Trị Gia Tăng (Proposals)

1. **Trải nghiệm máy quét mã vạch tối ưu (Barcode Scanner Native Support):**
   - Tự động bắt sự kiện phím tắt (ví dụ nhấn `F2` để nhảy nhanh vào ô quét Barcode ở bất kỳ vị trí nào trên trang).
   - Tự động xử lý ký tự kết thúc `Enter` từ máy quét phần cứng mà không gây reload trang không mong muốn.
2. **Cảnh báo phạt quá hạn trực quan (Overdue Fine Calculation):**
   - Mặc dù hệ thống có thể chưa tích hợp cổng thanh toán, giao diện vẫn nên tính toán số tiền phạt tham khảo:
     $$\text{Tiền phạt dự kiến} = \text{Số ngày quá hạn} \times \text{Đơn giá phạt quy định (ví dụ 2.000đ/ngày)}$$
   - Giúp thủ thư dễ dàng thu phạt trực tiếp tại quầy và ghi chú vào phiếu trả.
3. **Quản lý bồi thường khi Mất / Hỏng sách (Lost / Damaged Handling):**
   - Khi chọn Báo mất sách hoặc Sách hỏng nặng: Hệ thống tự động truy xuất `BookCopies.AcquisitionPrice` (Giá nhập sách) để gợi ý mức bồi thường cho độc giả ngay trong Modal trả sách.
4. **Mẫu In Phiếu Mượn / Phiếu Trả (Receipt Print View):**
   - Thiết kế giao diện in thu gọn (hỗ trợ khổ giấy K80 máy in nhiệt hóa đơn hoặc khổ A5):
     - Thông tin thư viện, Mã phiếu mượn/trả dạng Barcode.
     - Danh sách sách mượn, hạn trả từng cuốn, chữ ký bạn đọc và thủ thư.

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/CreateLoanDto.cs`.
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/ReturnBookItemDto.cs` (gồm `ReturnBookItemDto` và `ReturnMultipleItemsDto`).
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/LoanDetailDto.cs` và `LoanListDto.cs`.
  - [ ] Tạo file `SLib23T1080015.Models/DTOs/LoanSearchFilter.cs` (hỗ trợ tìm kiếm theo Mã phiếu, Mã thẻ, Tên bạn đọc, Tên sách, ISBN).
  - [ ] Thêm `RecentReturnDto` (lịch sử trả gần nhất) và `AvailableBookCopyDto` (tra cứu sách mượn).
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Khai báo `ILoanRepository.cs` trong `DataLayer.Interfaces` (bổ sung `GetRecentReturnsAsync` và `SearchAvailableCopiesAsync`).
  - [ ] Cài đặt `LoanRepository.cs` trong `DataLayer.SQLServer` với đầy đủ Transaction cho tạo phiếu và trả sách.
  - [ ] Đăng ký DI cho `ILoanRepository` trong `SLib23T1080015.WebApp/Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `LoanService.cs` trong `SLib23T1080015.BusinessLayer`.
  - [ ] Viết validation kiểm tra điều kiện mượn của độc giả (trạng thái thẻ, hết hạn thẻ, sách nợ quá hạn, hạn mức tối đa).
  - [ ] Viết nghiệp vụ tính toán hạn trả `DueAt` và xử lý cập nhật trạng thái phiếu (`Active` -> `Completed`).
  - [ ] Đăng ký DI cho `LoanService` trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Controller & API)**:
  - [ ] Cập nhật `BorrowingController.cs` với các action: `Index`, `Create`, `Details`, `ReturnItem`, `ReturnAll`, `CheckMember`, `CheckBarcode`, `SearchMembers`, `SearchAvailableBooks`.
  - [ ] Cập nhật `ReturnsController.cs` với các action: `Index`, `QuickReturn`.
- [ ] **Bước 5 (WebApp - Views & UI)**:
  - [ ] Xây dựng giao diện danh sách phiếu mượn (`Views/Borrowing/Index.cshtml`) có Toolbar, Search icon bên phải, Modal lọc và Filter chips.
  - [ ] Xây dựng giao diện lập phiếu mượn (`Views/Borrowing/Create.cshtml`) theo layout 2 cột: Thẻ độc giả + Bảng quét sách mượn.
  - [ ] Xây dựng giao diện chi tiết phiếu mượn (`Views/Borrowing/Details.cshtml`) có bảng `LoanItems`, modal trả từng cuốn/trả tất cả và bảng lịch sử các đợt trả.
  - [ ] Xây dựng giao diện quầy trả sách nhanh (`Views/Returns/Index.cshtml`) có trạm quét mã vạch và tab lịch sử các lượt trả gần nhất.
- [ ] **Bước 6 (Kiểm thử & Tích hợp)**:
  - [ ] Chạy luồng kiểm thử tạo phiếu mượn thành công (cả quét barcode và chọn qua modal).
  - [ ] Chạy luồng kiểm thử ràng buộc: thẻ hết hạn, độc giả đang nợ sách quá hạn, mượn vượt số lượng cho phép.
  - [ ] Chạy luồng kiểm thử trả sách từng cuốn, báo mất sách, báo sách hỏng.
  - [ ] Chạy luồng kiểm thử tự động chuyển trạng thái phiếu `Active` -> `Completed` khi trả hết.


