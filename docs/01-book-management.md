# Mô tả phân hệ đầu sách và bản sao

Tài liệu tóm tắt các đối tượng, luồng nghiệp vụ và các lớp xử lý của phân hệ quản lý sách.

## 1. Đối tượng và quan hệ

- **Đầu sách (`Books`)** mô tả tác phẩm: nhan đề, ISBN, nhà xuất bản, ngôn ngữ, năm xuất bản, mô tả và ảnh bìa. Tác giả và thể loại được liên kết qua `BookAuthors` và `BookCategories`. Đầu sách được ẩn/khôi phục bằng `IsActive`.
- **Bản sao (`BookCopies`)** là từng cuốn vật lý có `Barcode` duy nhất, vị trí, ngày và giá nhập, tình trạng (`New`, `Good`, `Fair`, `Damaged`) và trạng thái lưu thông (`Available`, `OnLoan`, `Reserved`, `Lost`, `Withdrawn`). Mọi giao dịch mượn gắn với bản sao, không gắn trực tiếp với đầu sách.
- **Phiếu nhập (`AcquisitionBatches`)** lưu mã phiếu, ngày, nhà cung cấp/nguồn và ghi chú. Mã theo dạng `PN-yyyyMMdd-NNN`, duy nhất toàn hệ thống.
- **Dòng phiếu (`AcquisitionBatchItems`)** nối phiếu với một đầu sách, số lượng và đơn giá riêng. Mỗi bản sao nhập theo phiếu liên kết tới cả `BatchId` và `BatchItemId`; `BatchItemId` có thể rỗng với dữ liệu bản sao không thuộc phiếu.

```text
Book 1 ── * BookCopies * ── 1 AcquisitionBatchItem * ── 1 AcquisitionBatch
Book * ── * Authors       (qua BookAuthors)
Book * ── * Categories    (qua BookCategories)
BookCopy 1 ── * LoanItems
```

## 2. Luồng nghiệp vụ

### Đầu sách

1. **Danh sách, tìm kiếm tức thời & lọc đa tiêu chí:** đi qua `BookController.Index` → `BookService.SearchAsync` → `BookRepository.SearchAsync`. Mặc định chỉ hiển thị đầu sách `IsActive = 1` (có tùy chọn `IncludeInactive` để khôi phục). Giao diện hỗ trợ tìm kiếm tức thời (AJAX Partial `_BookListTable.cshtml` + highlight từ khóa), lọc đa chọn theo thể loại/tác giả/NXB/ngôn ngữ, lọc tình trạng kho (`StockStatus`), sắp xếp theo nhiều tiêu chí (`SortBy`) và phân trang.
2. **Tạo/sửa:** đi qua `BookController.Create/Edit` → `BookService.AddAsync/UpdateAsync` → `BookRepository.AddAsync/UpdateAsync`. Chỉ **Nhan đề** bắt buộc; ISBN tùy chọn nhưng duy nhất. Tạo nhanh (`Create.cshtml`) có 2 chế độ lưu (`Lưu & Nhập tiếp` / `Lưu & Tiếp tục cập nhật`); khi sửa (`Edit.cshtml`) cho phép bổ sung dần Tác giả (Tom Select + tạo nhanh), Thể loại (Tom Select), Ảnh bìa và các thông tin khác mà không bắt buộc phải điền đủ ngay một lúc.
3. **Ảnh bìa:** kiểm tra loại JPG/PNG/WebP và giới hạn 5 MB. Khi sửa, ảnh cũ được giữ nếu không tải ảnh mới; file cũ chỉ bị xóa sau khi cập nhật dữ liệu thành công.
4. **Ẩn và khôi phục:** Ẩn đầu sách dùng `BookService.DeleteAsync`; không cho ẩn khi còn bản sao đang mượn. Khôi phục dùng `RestoreAsync` và kiểm tra lại ISBN.
5. **Xóa vĩnh viễn (`ADMIN`):** dùng `BookController.DeletePermanent` → `BookService.DeletePermanentAsync` → `BookRepository.DeletePermanentBatchAsync` (dùng chung cho xóa đơn lẻ trên `Details`/menu `⋮` và xóa hàng loạt qua checkbox + Bulk Action Bar trên `Index`). Hệ thống kiểm tra lại từ DB và chỉ cho phép xóa các đầu sách có `CanDeletePermanently == true` (chưa từng phát sinh `LoanItems` và không có bản sao đang `OnLoan`/`Reserved`). Transaction xóa theo thứ tự `BookCopies` → `AcquisitionBatchItems` (tự dọn `AcquisitionBatches` rỗng) → `BookAuthors`/`BookCategories` → `Books`, sau đó mới xóa file ảnh bìa vật lý.

### Phiếu nhập và bản sao
1. **Quản lý danh sách phiếu nhập (`/Acquisition/Index`):** Giao diện bảng gồm *Mã phiếu, Ngày nhập, Nhà cung cấp, Số đầu sách, Tổng số cuốn, Tổng tiền, Người lập*, nút Xem chi tiết và nút `+ Lập phiếu nhập mới` (trỏ thẳng sang `/Book/Receive`). Hỗ trợ tìm kiếm nhanh, lọc theo khoảng ngày, sắp xếp và phân trang.
2. **Chi tiết phiếu nhập (`/Acquisition/Details/{id}`):** Hiển thị thông tin chung của phiếu, bên dưới là bảng các đầu sách đã nhập kèm danh sách mã cá biệt (`Barcode`) tự động tạo ra từ phiếu đó (bấm vào mã vạch mở lịch sử bản sao `CopyHistory`), kèm nút in tem toàn bộ phiếu.


1. **Nhập kho độc lập:** `GET/POST /Book/Receive` hiển thị phiếu gồm thông tin chung và nhiều dòng đầu sách. Mỗi dòng có số lượng, đơn giá, vị trí và tình trạng riêng.
2. **Chọn đầu sách:** giao diện gọi `/Book/FindBooks` để tìm sách đang hoạt động. Nếu chưa có sách, `/Book/QuickCreateBook` tạo nhanh đầu sách với nhan đề bắt buộc, ISBN và metadata tùy chọn; sách mới được chọn ngay vào dòng hiện tại.
3. **Ghi phiếu:** `AcquisitionBatchService.CreateAsync` kiểm tra ngày, đầu sách, số lượng, giá, vị trí và tình trạng. `AcquisitionBatchRepository.CreateInvoiceAsync` mở transaction, cấp mã phiếu theo ngày bằng khóa ứng dụng, sau đó ghi phiếu, các dòng và bản sao. Lỗi ở bất kỳ bước nào rollback toàn bộ.
4. **Cấp mã vạch:** mã theo dạng `yyyyNNNNNN`, tăng toàn hệ thống trong transaction nhập phiếu. Mỗi bản sao được tạo với trạng thái `Available` và liên kết đúng dòng nhập.
5. **Lối tắt tại chi tiết đầu sách:** nút “Nhập bản sao” mở `/Book/Receive?bookId=...`, tạo sẵn một dòng cho đầu sách đang xem; việc lưu vẫn theo cùng luồng phiếu nhập.
6. **Sửa thông tin phiếu:** từ chi tiết đầu sách có thể sửa ngày, nhà cung cấp, ghi chú của phiếu và đơn giá của dòng đầu sách đang xem. Ngày phiếu được đồng bộ cho các bản sao thuộc phiếu; giá chỉ đồng bộ cho dòng đang chọn.

### Quản lý bản sao sau nhập

- `BookCopyService.UpdateAsync` cập nhật vị trí, ghi chú, tình trạng và cho phép đổi trạng thái giữa `Available` và `Withdrawn`. Các trạng thái mượn/đặt/mất phải đi qua nghiệp vụ mượn-trả.
- `BulkUpdateLocationAsync` và `BulkUpdateStateAsync` cập nhật hàng loạt theo đầu sách; bản sao đang mượn/đặt/mất không được đổi trạng thái tùy ý.
- `DeleteAsync` và `BulkSoftDeleteAsync` chỉ xóa mềm bản sao chưa có lịch sử mượn/đang được sử dụng. Nếu đã phát sinh lịch sử, chuyển sang `Withdrawn`.
- `PrintLabels` in mã vạch cho các bản sao được chọn; `CopyHistory` hiển thị thông tin một bản sao.

## 3. Các lớp và điểm vào chính

| Thành phần | Trách nhiệm |
| --- | --- |
| `BookController.cs`, `BookController.Copies.cs`, `BookController.Acquisitions.cs` | Routes cho danh mục, chi tiết, ẩn/khôi phục, xóa vĩnh viễn (`ADMIN`), thao tác bản sao, lập phiếu và Quick-Create. |
| `BookService` | Kiểm tra và xử lý vòng đời đầu sách, ISBN, ảnh bìa, xóa vĩnh viễn (`DeletePermanentAsync`). |
| `BookCopyService` | Kiểm tra và xử lý bản sao đơn lẻ/hàng loạt, vị trí, trạng thái, xóa mềm và in tem. |
| `AcquisitionBatchService` | Kiểm tra phiếu và từng dòng trước khi ghi nhập kho. |
| `IBookRepository` / `BookRepository` | Tìm kiếm, đọc, tạo, sửa, ẩn/khôi phục, kiểm tra `CanDeletePermanently` và xóa vĩnh viễn trong transaction. |
| `IBookCopyRepository` / `BookCopyRepository` | Đọc và cập nhật bản sao, kiểm tra mã vạch/lịch sử sử dụng. |
| `IAcquisitionBatchRepository` / `AcquisitionBatchRepository` | Đọc/sửa phiếu; ghi phiếu, dòng và bản sao trong transaction. |
| `BookDtos.cs`, `Entities/` | DTO cho đầu sách (`CanDeletePermanently`), bản sao, phiếu nhập và entity tương ứng. |
| `_BookListTable.cshtml`, `book-index.js`, `_BookCopiesSection.cshtml`, `book-details.js` | Partial views và JS cho tìm kiếm tức thời, highlight, chọn/xóa hàng loạt, lọc và sắp xếp bảng. |

## 4. Cơ sở dữ liệu và script

- `docs/sql/QLThuVien.sql` tạo cấu trúc mới, gồm `AcquisitionBatches`, `AcquisitionBatchItems` và liên kết phiếu trên `BookCopies`.
- Với cơ sở dữ liệu đã có lô nhập một đầu sách, chạy `docs/sql/03-upgrade_acquisition_invoices.sql`. Script chuyển mỗi lô cũ thành một phiếu có một dòng, giữ mã phiếu và gắn lại bản sao.
- Mỗi phiếu chỉ có tối đa một dòng cho một đầu sách; số lượng mỗi dòng từ 1 đến 500. `BatchCode` có unique constraint/index để bảo vệ tính duy nhất.
