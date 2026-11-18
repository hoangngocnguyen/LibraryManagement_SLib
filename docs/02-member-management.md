# Đặc Tả Kỹ Thuật & Kế Hoạch Triển Khai: Phân Hệ Quản Lý Độc Giả (Member)

> **Mục tiêu module:** Quản lý hồ sơ độc giả (bạn đọc), phát hành thẻ thư viện, gia hạn thẻ, quản lý trạng thái thẻ (hoạt động, tạm khóa, hết hạn, đóng thẻ), và theo dõi lịch sử mượn trả của từng độc giả.

---

## 1. Nghiệp Vụ & Quy Trình Xử Lý

### 1.1. Vòng đời Thẻ Độc Giả (Member Lifecycle)

```mermaid
stateDiagram-v2
    [*] --> Active : Đăng ký thẻ mới
    Active --> Suspended : Vi phạm / Tạm khóa thẻ
    Suspended --> Active : Mở khóa thẻ
    Active --> Expired : Hết hạn sử dụng (ExpiredAt < Today)
    Expired --> Active : Gia hạn thẻ mới
    Active --> Closed : Đóng thẻ / Rời trường
    Suspended --> Closed : Đóng thẻ
```

- **`MemberStatus`**:
  - `Active`: Thẻ hoạt động bình thường, được phép mượn sách.
  - `Suspended`: Thẻ bị tạm khóa (do có sách quá hạn lâu ngày, vi phạm nội quy thư viện...). Không cho mượn sách mới.
  - `Expired`: Thẻ đã quá hạn `ExpiredAt`. Cần gia hạn thẻ để tiếp tục mượn.
  - `Closed`: Thẻ đã bị đóng vĩnh viễn (đã tốt nghiệp, thôi học hoặc hủy thẻ).

### 1.2. Quy tắc nghiệp vụ

1. **Mã Thẻ Bạn Đọc (`MemberCode`)**:
   - Phải là duy nhất trong toàn hệ thống.
   - Có thể nhập thủ công (theo Mã số sinh viên / Mã cán bộ) hoặc hệ thống tự sinh theo mẫu: `DG{yyyy}{STT:D4}` (Ví dụ: `DG20260001`).
2. **Loại bạn đọc (`MemberTypeId`)**:
   - Bắt buộc phải chọn (Sinh viên, Giảng viên, Nghiên cứu sinh...).
   - Loại bạn đọc sẽ quyết định số lượng sách tối đa được mượn (`MaxActiveLoans`) và số ngày được mượn mỗi lượt (`LoanPeriodDays`).
3. **Thời hạn thẻ (`ExpiredAt`)**:
   - Mặc định: Ngày hết hạn bằng `RegisteredAt + 1 năm` (hoặc tính theo niên khóa).
   - Nếu `ExpiredAt = null`: Thẻ có giá trị vô thời hạn.
4. **Xóa độc giả**:
   - Không được xóa độc giả (`DELETE`) nếu độc giả đó đã từng có phiếu mượn trong bảng `Loans`.
   - Nếu muốn ngừng sử dụng: chuyển trạng thái sang `Closed`.

---

## 2. Thiết Kế DTOs & Models (`SLib23T1080015.Models`)

Tạo các class trong `SLib23T1080015.Models/DTOs`:

### 2.1. `MemberEditDto.cs` (Input tạo / cập nhật độc giả)
```csharp
using System.ComponentModel.DataAnnotations;

namespace SLib23T1080015.Models.DTOs
{
    public class MemberEditDto
    {
        public int MemberId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã thẻ độc giả.")]
        [MaxLength(50)]
        public string MemberCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn loại độc giả.")]
        public int MemberTypeId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        public string? Gender { get; set; } // Male, Female, Other

        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [MaxLength(100)]
        public string? Email { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [MaxLength(20)]
        public string? Phone { get; set; }

        [MaxLength(255)]
        public string? Address { get; set; }

        [MaxLength(100)]
        public string? Organization { get; set; } // Lớp / Khoa / Phòng ban

        [DataType(DataType.Date)]
        public DateTime? ExpiredAt { get; set; }

        public string MemberStatus { get; set; } = DatabaseConstant.MEMBERS_MEMBERSTATUS_ACTIVE;
        public string? Notes { get; set; }
    }
}
```

### 2.2. `MemberListDto.cs` & `MemberDetailDto.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class MemberListDto
    {
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string MemberTypeName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Organization { get; set; }
        public DateTime RegisteredAt { get; set; }
        public DateTime? ExpiredAt { get; set; }
        public string MemberStatus { get; set; } = string.Empty;
        public int CurrentBorrowingCount { get; set; } // Số sách đang mượn hiện tại
        public bool IsCardExpired => ExpiredAt.HasValue && ExpiredAt.Value.Date < DateTime.Today;
    }

    public class MemberDetailDto : MemberListDto
    {
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
        public int MaxActiveLoans { get; set; }
        public int LoanPeriodDays { get; set; }
        public List<LoanListDto> RecentLoans { get; set; } = new(); // Lịch sử mượn trả gần nhất
    }
}
```

### 2.3. `MemberSearchFilter.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class MemberSearchFilter
    {
        public string? SearchKeyword { get; set; } // Mã thẻ, tên, email, sđt, tổ chức
        public int? MemberTypeId { get; set; }
        public string? MemberStatus { get; set; }
        public bool? OnlyActive { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
```

---

## 3. Thiết Kế Data Layer (`DataLayer.Interfaces` & `DataLayer.SQLServer`)

### 3.1. Interface: `IMemberRepository.cs`
Tạo trong `SLib23T1080015.DataLayer.Interfaces/IMemberRepository.cs`:
```csharp
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface IMemberRepository
    {
        Task<(IList<MemberListDto> Items, int TotalCount)> SearchAsync(MemberSearchFilter filter);
        Task<MemberDetailDto?> GetDetailAsync(int memberId);
        Task<Member?> GetByIdAsync(int memberId);
        Task<Member?> GetByCodeAsync(string memberCode);
        Task<int> AddAsync(Member member);
        Task<bool> UpdateAsync(Member member);
        Task<bool> UpdateStatusAsync(int memberId, string status);
        Task<bool> ExtendExpirationAsync(int memberId, DateTime newExpirationDate);
        Task<bool> IsCodeDuplicatedAsync(string memberCode, int excludeMemberId);
        Task<bool> HasLoanHistoryAsync(int memberId);
        Task<bool> DeleteAsync(int memberId);
    }
}
```

---

## 4. Thiết Kế Business Layer (`SLib23T1080015.BusinessLayer`)

Tạo `MemberService.cs`:

### 4.1. Nghiệp vụ & Validation:
- **Kiểm tra trùng mã thẻ**: Gọi `IsCodeDuplicatedAsync`.
- **Kiểm tra ngày hết hạn**: `ExpiredAt` không được nhỏ hơn ngày đăng ký `RegisteredAt`.
- **Gia hạn thẻ**: Cho phép gia hạn thêm `n` tháng hoặc đến ngày chỉ định.
- **Khóa / Mở khóa thẻ**: Thay đổi trạng thái giữa `Active` và `Suspended`.
- **Xóa thẻ**: Nếu `HasLoanHistoryAsync` trả về true -> Ném `BusinessException("Độc giả đã có lịch sử mượn trả, không thể xóa. Bạn có thể chuyển trạng thái sang Đóng thẻ (Closed).")`.

### 4.1. Nghiệp vụ & Validation

#### a) Tạo / cập nhật độc giả
- **Trùng mã thẻ**: gọi `IsCodeDuplicatedAsync(MemberCode, excludeMemberId)`. Nếu trùng -> ném `BusinessException("Mã thẻ độc giả đã tồn tại.")`. Khi cập nhật phải loại trừ chính bản ghi đang sửa.
- **Không đổi mã thẻ sau khi tạo**: `MemberCode` đã gắn với phiếu mượn, nên khi cập nhật bỏ qua giá trị client gửi lên.
- **Loại độc giả hợp lệ**: `MemberTypeId` phải tồn tại và `MemberTypes.IsActive = true`. Nếu không -> ném `BusinessException("Loại độc giả không tồn tại hoặc đã bị ẩn.")`. Dropdown chỉ liệt kê các loại đang hoạt động.
- **Độc giả đang thuộc loại đã bị ẩn**: vẫn hiển thị tên loại bình thường. Chỉ kiểm tra `IsActive` khi người dùng **đổi sang** loại khác; nếu không đổi `MemberTypeId` thì không kiểm tra.
- **Đổi loại độc giả**: nếu `CurrentBorrowingCount` lớn hơn `MaxActiveLoans` của loại mới -> từ chối.
- **Ngày hết hạn**: `ExpiredAt` phải **lớn hơn** `RegisteredAt`. Nếu để trống khi tạo mới thì hệ thống tự đặt theo hằng số thời hạn mặc định của thẻ.
- **Trạng thái khi tạo mới**: luôn là `Active`, bỏ qua giá trị client gửi lên.
- **Cập nhật thông tin không được thay đổi `ExpiredAt` và `MemberStatus`**: hai trường này chỉ đổi qua chức năng Gia hạn thẻ và Khóa / Mở khóa / Đóng thẻ, để không có đường lách quy tắc.
- **Dữ liệu khác**: `DateOfBirth` không ở tương lai; `Gender` thuộc `Male / Female / Other`.

#### b) Gia hạn thẻ
> Lưu ý: đây là gia hạn **thẻ độc giả** (`ExpiredAt`), khác với `MaxRenewals` của loại độc giả là số lần gia hạn **sách đang mượn**.

Điều kiện được gia hạn:
- `MemberStatus` phải là `Active`. Thẻ `Suspended` phải mở khóa trước; thẻ `Closed` không được gia hạn.
- Thẻ đã hết hạn (`IsCardExpired = true`) vẫn được gia hạn.

Hai cách gia hạn (chỉ chọn một):
- **Thêm `n` tháng**: `n` từ 1 đến `MaxRenewMonths` mỗi lần (hằng số cấu hình, ví dụ 12).
  - Thẻ còn hạn: `ExpiredAt mới = ExpiredAt cũ + n tháng`.
  - Thẻ đã hết hạn: `ExpiredAt mới = hôm nay + n tháng`.
- **Đến ngày chỉ định**: `NewExpiredAt` do người dùng nhập.

Ràng buộc chung cho cả hai cách:
- `ExpiredAt mới` phải **lớn hơn** `ExpiredAt cũ` và lớn hơn hôm nay.
- `ExpiredAt mới` không được vượt `hôm nay + MaxCardValidityMonths` (hằng số cấu hình, ví dụ 48 tháng). Đây là chốt chặn chống gia hạn vô hạn: bấm bao nhiêu lần cũng không vượt trần.
- Nếu `ExpiredAt cũ` đã chạm trần -> báo "Thẻ đã đạt thời hạn tối đa, không thể gia hạn thêm".
- **Chống bấm đúp**: câu `UPDATE` có điều kiện `WHERE MemberId = @Id AND ExpiredAt = @OldExpiredAt`. Nếu không có dòng nào bị ảnh hưởng -> báo "Dữ liệu đã thay đổi, vui lòng tải lại".
- Giao diện vô hiệu hóa nút sau khi bấm.

#### c) Khóa / Mở khóa / Đóng thẻ
| Từ | Đến | Cho phép | Điều kiện |
|---|---|---|---|
| `Active` | `Suspended` | Có | Nên nhập lý do, ghi vào `Notes` |
| `Suspended` | `Active` | Có | Không có điều kiện thêm |
| `Active` / `Suspended` | `Closed` | Có | `CurrentBorrowingCount = 0` |
| `Closed` | bất kỳ | Không | Muốn dùng lại thì tạo thẻ mới |

- Chuyển sang đúng trạng thái hiện tại, hoặc chuyển ngoài bảng trên -> ném `BusinessException`.
- Thẻ `Suspended`: không được mượn mới, nhưng vẫn được trả sách đang mượn.
- **"Hết hạn" không phải trạng thái lưu trong DB**: luôn tính từ `ExpiredAt` qua `IsCardExpired`. Thẻ hết hạn không được mượn mới.

#### d) Xóa thẻ
- Gọi `HasLoanHistoryAsync(MemberId)`. Nếu `true` -> ném `BusinessException("Độc giả đã có lịch sử mượn trả, không thể xóa. Bạn có thể chuyển trạng thái sang Đóng thẻ (Closed).")`.
- Nếu `false` (thẻ tạo nhầm, chưa phát sinh gì) -> cho phép xóa.

#### e) Điều kiện mượn sách (module mượn trả kiểm tra, ghi ở đây để đồng bộ)
- `MemberStatus = Active` và thẻ chưa hết hạn (`IsCardExpired = false`).
- `CurrentBorrowingCount < MaxActiveLoans` của loại độc giả. Nếu `MaxActiveLoans = 0` thì loại này không được mượn.
- Hạn trả của phiếu mượn = ngày mượn + `LoanPeriodDays` của loại độc giả.
- Số lần gia hạn **sách** của một phiếu mượn không vượt `MaxRenewals` của loại độc giả.

---

## 5. Thiết Kế Web App (`SLib23T1080015.WebApp`)

### 5.1. Routes & Controller: `MemberController.cs`

| Method | URL | Chức năng | View / Kết quả |
| :--- | :--- | :--- | :--- |
| `GET` | `/Member` | Danh sách độc giả | `Views/Member/Index.cshtml` |
| `GET` | `/Member/Create` | Màn hình đăng ký thẻ mới | `Views/Member/Create.cshtml` |
| `POST` | `/Member/Create` | Lưu độc giả mới | Redirect to `Details` |
| `GET` | `/Member/Edit/{id}` | Sửa thông tin độc giả | `Views/Member/Edit.cshtml` |
| `POST` | `/Member/Edit/{id}` | Cập nhật thông tin | Redirect to `Details` |
| `GET` | `/Member/Details/{id}` | Hồ sơ chi tiết & Lịch sử mượn | `Views/Member/Details.cshtml` |
| `POST` | `/Member/ChangeStatus` | Đổi trạng thái (Active/Suspended/Closed) | AJAX JSON |
| `POST` | `/Member/ExtendCard` | Gia hạn thẻ thư viện | AJAX JSON |

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

Khi bạn muốn triển khai module này, hãy tag file này và yêu cầu triển khai theo các bước sau:

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo `MemberEditDto.cs` trong `SLib23T1080015.Models/DTOs`.
  - [ ] Tạo `MemberListDto.cs` và `MemberDetailDto.cs`.
  - [ ] Tạo `MemberSearchFilter.cs`.
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Tạo interface `IMemberRepository.cs`.
  - [ ] Cài đặt `MemberRepository.cs` bằng Dapper trong `DataLayer.SQLServer`.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `MemberService.cs` với các luật kiểm tra logic và bảo toàn lịch sử giao dịch.
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Controller)**:
  - [ ] Tạo `MemberController.cs` xử lý CRUD và các thao tác đổi trạng thái / gia hạn.
- [ ] **Bước 5 (WebApp - Views & UI)**:
  - [ ] View `Index.cshtml`: Bảng danh sách độc giả kèm huy hiệu badge trạng thái (Active xanh lá, Suspended vàng, Expired đỏ, Closed xám).
  - [ ] View `Create.cshtml` & `Edit.cshtml`: Form nhập liệu thân thiện.
  - [ ] View `Details.cshtml`: Thẻ bạn đọc (ID Card style) và bảng lịch sử các lần mượn sách.
- [ ] **Bước 6 (Kiểm thử)**:
  - [ ] Thêm độc giả mới, kiểm tra trùng mã thẻ.
  - [ ] Thử nghiệm thao tác khóa thẻ và gia hạn thẻ.

