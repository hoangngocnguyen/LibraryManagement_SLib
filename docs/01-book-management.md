# Đặc Tả Kỹ Thuật & Kế Hoạch Triển Khai: Phân Hệ Quản Lý Sách & Bản Sao (Book & BookCopy)

> **Mục tiêu module:** Quản lý danh mục đầu sách (Books), mối quan hệ đa-đa với Tác giả (Authors) và Thể loại (Categories), cùng với danh sách các cuốn sách vật lý (BookCopies) gắn mã vạch (Barcode), tình trạng sách và vị trí kệ lưu trữ (Locations).

---

## 1. Nghiệp Vụ & Quy Trình Xử Lý

### 1.1. Mô hình Phân cấp: Đầu Sách (Book) vs Bản Sao Vật Lý (BookCopy)

- **Đầu sách (`Book`)**: Đại diện cho thông tin thư mục chung của một tác phẩm (Nhan đề, ISBN, Nhà xuất bản, Ngôn ngữ, Năm XB, Số trang, Mô tả tóm tắt, Ảnh bìa). Xóa mềm bằng `IsActive = false`.
- **Quan hệ N-N**:
  - Một đầu sách có thể do một hoặc nhiều tác giả sáng tác (`BookAuthors`).
  - Một đầu sách có thể thuộc một hoặc nhiều thể loại (`BookCategories`).
- **Bản sao vật lý (`BookCopy`)**: Mỗi cuốn sách cụ thể trên giá sách có một mã vạch (`Barcode`) duy nhất. Độc giả mượn là mượn từng `BookCopy`.
  - Thuộc tính quan trọng: `Barcode` (duy nhất), `LocationId` (vị trí kệ sách), `AcquisitionDate`, `AcquisitionPrice`.
  - Tình trạng vật lý (`CopyCondition`): `New`, `Good`, `Fair`, `Damaged`.
  - Trạng thái lưu thông (`CopyStatus`): `Available`, `OnLoan`, `Reserved`, `Lost`, `Withdrawn`.

```mermaid
erDiagram
    BOOK ||--o{ BOOKAUTHOR : has
    AUTHOR ||--o{ BOOKAUTHOR : writes
    BOOK ||--o{ BOOKCATEGORY : has
    CATEGORY ||--o{ BOOKCATEGORY : categorizes
    PUBLISHER ||--o{ BOOK : publishes
    LANGUAGE ||--o{ BOOK : in
    BOOK ||--o{ BOOKCOPY : "contains copies"
    LOCATION ||--o{ BOOKCOPY : stores
    BOOKCOPY ||--o{ LOANITEM : borrowed_in
```

### 1.2. Quy tắc nghiệp vụ

1. **Thêm mới đầu sách**:
   - `Title` là bắt buộc, độ dài tối đa 255 ký tự.
   - `ISBN` là tùy chọn; nếu có thì phải duy nhất trong toàn bộ hệ thống.
   - Phải chọn ít nhất 1 Tác giả và ít nhất 1 Thể loại.
   - Hỗ trợ tải lên (Upload) file ảnh bìa sách trong `wwwroot/uploads/books/`; tên file chuẩn hóa từ nhan đề (slug không dấu, tối đa 60 ký tự) kèm mã ngắn chống trùng, ví dụ `lap-trinh-web-a1b2c3d4.jpg`.
   - Khi sửa đầu sách mà không chọn ảnh mới, giữ nguyên ảnh hiện tại. Khi chọn ảnh mới, chỉ xóa file ảnh cũ sau khi cập nhật database thành công. Nếu cập nhật database thất bại, xóa file ảnh mới vừa tải lên và giữ ảnh cũ.
2. **Sinh mã vạch cho bản sao (`BookCopy.Barcode`)**:
   - Khi nhập số lượng bản sao mới cho một đầu sách, hệ thống hỗ trợ sinh mã vạch tự động theo format: `BC{BookId:D6}-{Số bản sao:D3}` (Ví dụ: `BC000102-001`, `BC000102-002`) hoặc cho phép quét mã vạch có sẵn dán trên gáy sách.
3. **Xóa bản sao & Xóa đầu sách**:
   - Bản sao chỉ được xóa nếu chưa từng phát sinh mượn trong `LoanItems` (kiểm tra `InUse`). Nếu đã có lịch sử mượn, chỉ được chuyển trạng thái sang `Withdrawn` (Thanh lý/Loại bỏ khỏi lưu thông).
   - Đầu sách chỉ được xóa mềm (`IsActive = false`) nếu tất cả các bản sao của nó không còn cuốn nào đang cho mượn (`CopyStatus != 'OnLoan'`).

---

## 2. Thiết Kế DTOs & Models (`SLib23T1080015.Models`)

Tạo các class trong `SLib23T1080015.Models/DTOs`:

### 2.1. `BookEditDto.cs` (Input tạo / sửa đầu sách)
```csharp
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace SLib23T1080015.Models.DTOs
{
    public class BookEditDto
    {
        public int BookId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nhan đề sách.")]
        [MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Subtitle { get; set; }

        [MaxLength(20)]
        public string? ISBN { get; set; }

        public int? PublisherId { get; set; }
        public int? LanguageId { get; set; }
        public short? PublicationYear { get; set; }
        public string? Edition { get; set; }
        public string? Description { get; set; }
        public int? PageCount { get; set; }
        public string? CoverImagePath { get; set; }

        // Danh sách ID tác giả và thể loại được chọn
        public List<int> SelectedAuthorIds { get; set; } = new();
        public List<int> SelectedCategoryIds { get; set; } = new();

        // File upload ảnh bìa nếu có
        public IFormFile? CoverImageFile { get; set; }
    }
}
```

### 2.2. `BookDetailDto.cs` & `BookListDto.cs` (Output xem sách)
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class BookListDto
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? ISBN { get; set; }
        public string? PublisherName { get; set; }
        public string? LanguageName { get; set; }
        public short? PublicationYear { get; set; }
        public string? CoverImagePath { get; set; }
        public string AuthorsSummary { get; set; } = string.Empty;     // Tên các tác giả ghép chuỗi
        public string CategoriesSummary { get; set; } = string.Empty;  // Tên các thể loại ghép chuỗi
        public int TotalCopies { get; set; }                            // Tổng số bản sao
        public int AvailableCopies { get; set; }                        // Số bản sao sẵn sàng cho mượn
        public bool IsActive { get; set; }
    }

    public class BookDetailDto : BookListDto
    {
        public string? Subtitle { get; set; }
        public string? Edition { get; set; }
        public string? Description { get; set; }
        public int? PageCount { get; set; }
        public List<BookCopyItemDto> Copies { get; set; } = new();
    }

    public class BookCopyItemDto
    {
        public int BookCopyId { get; set; }
        public int BookId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public int? LocationId { get; set; }
        public string? LocationName { get; set; }
        public DateTime? AcquisitionDate { get; set; }
        public decimal? AcquisitionPrice { get; set; }
        public string CopyCondition { get; set; } = string.Empty;
        public string CopyStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }
}
```

### 2.3. `BookSearchFilter.cs`
```csharp
namespace SLib23T1080015.Models.DTOs
{
    public class BookSearchFilter
    {
        public string? SearchKeyword { get; set; } // Tìm theo Title, ISBN, Tác giả
        public int? CategoryId { get; set; }
        public int? AuthorId { get; set; }
        public int? PublisherId { get; set; }
        public int? LanguageId { get; set; }
        public bool? OnlyAvailable { get; set; } // Chỉ lấy sách còn bản sao Available
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 12;
    }
}
```

---

## 3. Thiết Kế Data Layer (`DataLayer.Interfaces` & `DataLayer.SQLServer`)

### 3.1. Interface: `IBookRepository.cs`
```csharp
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface IBookRepository
    {
        Task<(IList<BookListDto> Items, int TotalCount)> SearchAsync(BookSearchFilter filter);
        Task<BookDetailDto?> GetDetailAsync(int bookId);
        Task<Book?> GetByIdAsync(int bookId);
        Task<int> AddAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds);
        Task<bool> UpdateAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds);
        Task<bool> SoftDeleteAsync(int bookId);
        Task<bool> IsIsbnDuplicatedAsync(string isbn, int excludeBookId);
    }
}
```

### 3.2. Interface: `IBookCopyRepository.cs`
```csharp
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.Interfaces
{
    public interface IBookCopyRepository
    {
        Task<IList<BookCopyItemDto>> GetByBookIdAsync(int bookId);
        Task<BookCopy?> GetByIdAsync(int bookCopyId);
        Task<BookCopyItemDto?> GetByBarcodeAsync(string barcode);
        Task<int> AddAsync(BookCopy copy);
        Task<int> AddBatchAsync(IEnumerable<BookCopy> copies);
        Task<bool> UpdateAsync(BookCopy copy);
        Task<bool> UpdateStatusAsync(int bookCopyId, string status, string? condition = null);
        Task<bool> DeleteAsync(int bookCopyId);
        Task<bool> IsInUseAsync(int bookCopyId);
        Task<bool> IsBarcodeDuplicatedAsync(string barcode, int excludeId);
    }
}
```

---

## 4. Thiết Kế Business Layer (`SLib23T1080015.BusinessLayer`)

Tạo `BookService.cs` và `BookCopyService.cs`:

### 4.1. `BookService`
- **Thêm/Sửa đầu sách**:
  - Kiểm tra `Title` không rỗng.
  - Kiểm tra trùng lặp `ISBN` qua `IsIsbnDuplicatedAsync`.
  - Lưu ảnh bìa với tên file slug từ nhan đề kèm mã ngắn duy nhất; lưu URL vào database.
  - Khi sửa, không tải ảnh mới thì giữ ảnh cũ. Khi có ảnh mới, chỉ xóa ảnh cũ sau khi repository cập nhật thành công; nếu repository lỗi thì xóa ảnh mới tải lên để tránh file mồ côi và giữ nguyên ảnh cũ.
  - Gọi Repository để thực hiện lưu Book, đồng thời xóa/chèn các bản ghi tương ứng trong `BookAuthors` và `BookCategories` trong một Transaction.
- **Xóa đầu sách**:
  - Kiểm tra xem có bản sao nào đang `OnLoan` không. Nếu có -> Ném lỗi `InvalidOperationException("Không thể ẩn đầu sách khi còn bản sao đang được mượn.")`.
  - Thực hiện Soft-delete (`IsActive = false`).

### 4.2. `BookCopyService`
- **Thêm danh sách bản sao (Nhập kho hàng loạt)**:
  - Cho phép người dùng nhập số lượng bản sao cần thêm (ví dụ nhập 5 cuốn).
  - Tự động sinh `Barcode` và chèn hàng loạt vào bảng `BookCopies`.
- **Cập nhật tình trạng / vị trí**:
  - Điều chỉnh kệ lưu trữ (`LocationId`).
  - Ghi nhận thanh lý (`CopyStatus = 'Withdrawn'`).

---

## 5. Thiết Kế Web App (`SLib23T1080015.WebApp`)

### 5.1. Routes & Controller: `BookController.cs`

| Method | URL | Chức năng | View / Kết quả |
| :--- | :--- | :--- | :--- |
| `GET` | `/Book` | Danh sách đầu sách | `Views/Book/Index.cshtml` (Grid/Table view, bộ lọc) |
| `GET` | `/Book/Create` | Màn hình thêm đầu sách | `Views/Book/Create.cshtml` |
| `POST` | `/Book/Create` | Lưu đầu sách mới | Redirect to `Details` |
| `GET` | `/Book/Edit/{id}` | Màn hình sửa đầu sách | `Views/Book/Edit.cshtml` |
| `POST` | `/Book/Edit/{id}` | Cập nhật đầu sách | Redirect to `Details` |
| `GET` | `/Book/Details/{id}` | Chi tiết sách & danh sách bản sao | `Views/Book/Details.cshtml` |
| `POST` | `/Book/Delete/{id}` | Ẩn đầu sách (Soft delete) | Redirect to `Index` |
| `POST` | `/Book/AddCopies` | Nhập bản sao sách mới | Redirect to `Details` |
| `POST` | `/Book/UpdateCopyStatus` | Cập nhật trạng thái cuốn sách | JSON response |

---

## 6. Kế Hoạch Triển Khai Từng Bước (Implementation Checklist)

Khi bạn muốn triển khai module này, hãy tag file này và yêu cầu triển khai theo các bước sau:

- [ ] **Bước 1 (Models & DTOs)**:
  - [ ] Tạo `BookEditDto.cs` trong `SLib23T1080015.Models/DTOs`.
  - [ ] Tạo `BookListDto.cs`, `BookDetailDto.cs`, `BookCopyItemDto.cs`.
  - [ ] Tạo `BookSearchFilter.cs`.
- [ ] **Bước 2 (DataLayer)**:
  - [ ] Tạo interface `IBookRepository.cs` và `IBookCopyRepository.cs`.
  - [ ] Cài đặt `BookRepository.cs` và `BookCopyRepository.cs` (Dapper + Transaction).
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 3 (BusinessLayer)**:
  - [ ] Cài đặt `BookService.cs` (validation, xử lý N-N, ảnh bìa).
  - [ ] Cài đặt `BookCopyService.cs` (sinh barcode, cập nhật vị trí/tình trạng).
  - [ ] Đăng ký DI trong `Program.cs`.
- [ ] **Bước 4 (WebApp - Controller)**:
  - [ ] Cài đặt các action trong `BookController.cs`.
  - [ ] Xử lý IFormFile upload hình ảnh bìa sách.
- [ ] **Bước 5 (WebApp - Views & UI)**:
  - [ ] View `Index.cshtml`: Hiển thị danh mục dạng thẻ card hoặc bảng, có thanh tìm kiếm và lọc.
  - [ ] View `Create.cshtml` / `Edit.cshtml`: Form nhập thông tin sách, chọn multi-select Tác giả và Thể loại (Select2 hoặc checkbox list).
  - [ ] View `Details.cshtml`: Tab thông tin chi tiết và Tab danh sách bản sao vật lý + Modal thêm bản sao.
- [ ] **Bước 6 (Kiểm thử)**:
  - [ ] Thêm sách mới kèm 2 tác giả, 2 thể loại và ảnh bìa.
  - [ ] Thêm 3 bản sao sách và kiểm tra sinh mã vạch.

