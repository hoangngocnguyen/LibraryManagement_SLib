# Bản đồ Controller, View và AJAX

Đối chiếu từ `SLib23T1080015.WebApp/Controllers`, `Views` và script trong `wwwroot/js`. Sáu controller danh mục được liệt kê đầu tiên. Tên view bên dưới tính tương đối từ `Views/`; `_*.cshtml` là partial.

## 1. Controller danh mục dữ liệu dùng chung

### 1.1. `AuthorController`
- **Views:** `Author/Index.cshtml`, `Author/Edit.cshtml` (tạo/sửa), `Author/Delete.cshtml` (xác nhận xóa).
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST (action name `Delete`).
- **AJAX:** `QuickCreate` POST JSON → `id`, `name`; gọi từ TomSelect tại `Book/Edit.cshtml` qua `site.js`.

### 1.2. `CategoryController`
- **Views:** `Category/Index.cshtml`, `Category/Edit.cshtml` (tạo/sửa), `Category/Delete.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST.
- **AJAX:** Không có endpoint riêng.

### 1.3. `LanguageController`
- **Views:** `Language/Index.cshtml`, `Language/Edit.cshtml` (tạo/sửa), `Language/Delete.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST.
- **AJAX:** Không có endpoint riêng.

### 1.4. `LocationController`
- **Views:** `Location/Index.cshtml`, `Location/Edit.cshtml` (tạo/sửa), `Location/Delete.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST.
- **AJAX:** Không có endpoint riêng.

### 1.5. `MemberTypeController`
- **Views:** `MemberType/Index.cshtml`, `MemberType/Edit.cshtml` (tạo/sửa), `MemberType/Delete.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST.
- **AJAX:** Không có endpoint riêng.

### 1.6. `PublisherController`
- **Views:** `Publisher/Index.cshtml`, `Publisher/Edit.cshtml` (tạo/sửa), `Publisher/Delete.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` GET, `DeleteConfirmed` POST.
- **AJAX:** Không có endpoint riêng.

## 2. Controller nghiệp vụ

### 2.1. `BookController` (các file partial `BookController*.cs`)
- **Views:** `Book/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `Details.cshtml`, `Receive.cshtml`, `ReceiveSuccess.cshtml`, `PrintLabels.cshtml`, `CopyHistory.cshtml`.
- **Partials:** `_BookFilterForm.cshtml`, `_BookListTable.cshtml`, `_BookBulkActions.cshtml`, `_BookCopiesSection.cshtml`, `_BookCopyModals.cshtml`.
- **Actions:** `Index`, `Create`, `Edit`, `Details`, `Delete`, `DeletePermanent`, `Restore`, `AddCopies`, `DeleteCopy`, `UpdateCopyStatus`, `UpdateBatch`, `BulkMoveLocation`, `BulkUpdateState`, `BulkDeleteCopies`, `PrintLabels`, `CopyHistory`, `Receive`, `FindBooks`, `QuickCreateBook`, `ReceiveSuccess`, `PrintReceiptLabels`.
- **AJAX:** `Index` trả `_BookListTable` khi có header XHR; `book-index.js` gọi khi tìm/lọc/phân trang. `UpdateCopyStatus`, `UpdateBatch`, `BulkMoveLocation`, `BulkUpdateState`, `BulkDeleteCopies` nhận POST JSON; `book-details.js` gọi khi sửa bản sao/lô và thao tác hàng loạt.
- **Ghi chú:** GET `Book/Receive` chuyển sang `Acquisition/Receive`. `FindBooks` và `QuickCreateBook` trong `BookController.Acquisitions.cs` là endpoint tương thích; màn hình nhập phiếu hiện gọi các action cùng tên của `AcquisitionController`.

### 2.2. `AcquisitionController`
- **Views:** `Acquisition/Index.cshtml`, `Acquisition/Details.cshtml`; trang nhập và xác nhận dùng `Book/Receive.cshtml`, `Book/ReceiveSuccess.cshtml`.
- **Partial:** `_AcquisitionListTable.cshtml`.
- **Actions:** `Index`, `Details`, `Receive` GET/POST, `FindBooks`, `QuickCreateBook`, `ReceiveSuccess`.
- **AJAX:** `Index` có thể trả `_AcquisitionListTable` cho XHR (chưa thấy client hiện tại gọi nhánh này). `FindBooks` GET JSON được TomSelect gọi qua `site.js`; `QuickCreateBook` POST form-data được `acquisition-receive.js` gọi.

### 2.3. `MemberController`
- **Views:** `Member/Index.cshtml`, `Edit.cshtml` (tạo/sửa), `Details.cshtml`, `PrintCard.cshtml`, `PrintCards.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `Details`, `PrintCard`, `PrintCards`, `Delete`.
- **AJAX:** `ChangeStatus` và `ExtendCard` POST JSON; `site.js` gọi từ `Member/Details.cshtml`.
- **Ghi chú:** `PrintCards` nhận ID qua GET từ form mở tab mới, không phải AJAX.

### 2.4. `EmployeeController`
- **Views:** `Employee/Index.cshtml`, `Employee/Edit.cshtml` (tạo/sửa).
- **Actions:** `Index`, `Create` GET/POST, `Edit` GET/POST, `ToggleStatus` POST form.
- **AJAX:** Không có; đổi trạng thái gửi form rồi redirect.

### 2.5. `BorrowingController`
- **Views:** `Borrowing/Index.cshtml`, `Create.cshtml`, `Details.cshtml`, `PrintSlip.cshtml`; `Create` dùng `_CreateMemberPanel.cshtml`, `_CreateBooksPanel.cshtml`.
- **Actions:** `Index`, `Create` GET/POST, `Details`, `PrintSlip`, `ReturnItem`, `ReturnAll`, `SearchMembers`, `CheckMember`, `SearchAvailableBooks`, `CheckBarcode`, `Error`.
- **AJAX:** Bốn GET `SearchMembers`, `CheckMember/{id}`, `SearchAvailableBooks`, `CheckBarcode/{code}` được `loan-create.js` gọi trong luồng tra cứu/quét mượn sách.
- **Ghi chú:** `Error` gọi `View("Error!")`; hiện không có file view tên tương ứng trong `Views`. `ReturnsController.Error` cũng gọi tên view này.

### 2.6. `ReturnsController`
- **Views:** `Returns/Index.cshtml`.
- **Actions:** `Index`, `QuickReturn`, `Error`.
- **AJAX:** `QuickReturn` POST form-data trả JSON; script trong `Returns/Index.cshtml` gọi khi quét trả nhanh.

### 2.7. `HomeController`
- **Views:** `Home/Index.cshtml`, `Home/Privacy.cshtml`; `Error` dùng `Shared/Error.cshtml`.
- **Actions:** `Index`, `Privacy`, `Error`.
- **AJAX:** Không có endpoint riêng.

### 2.8. `AccountController`
- **Views:** `Account/Login.cshtml`, `Profile.cshtml`, `ChangePassword.cshtml`, `AccessDenied.cshtml`.
- **Actions:** `Login` GET/POST, `Logout` POST, `Profile` GET, `ChangePassword` GET/POST, `AccessDenied`.
- **AJAX:** Không có endpoint riêng.

## 3. View dùng chung

- `Shared/_Layout.cshtml`, `_PartialHeader.cshtml`, `_PartialSideBar.cshtml`, `_PartialFooter.cshtml`: layout và điều hướng.
- `Shared/_Alerts.cshtml`, `_ValidationScriptsPartial.cshtml`: thông báo và kiểm tra form.
- `Shared/_ReturnItemModal.cshtml`, `_ReportLostModal.cshtml`: modal mượn/trả.
- `Shared/Error.cshtml`: lỗi dùng chung.

## 4. Luồng AJAX/JSON tìm thấy trong client

1. **Tác giả:** `AuthorController.QuickCreate` ← `site.js` ← TomSelect tại `Book/Edit`.
2. **Nhập phiếu:** `AcquisitionController.FindBooks` ← `site.js`/TomSelect; `AcquisitionController.QuickCreateBook` ← `acquisition-receive.js`.
3. **Danh sách sách:** `BookController.Index` trả partial ← `book-index.js`.
4. **Bản sao/phiếu nhập:** `BookController.UpdateCopyStatus`, `UpdateBatch`, `BulkMoveLocation`, `BulkUpdateState`, `BulkDeleteCopies` ← `book-details.js`.
5. **Độc giả:** `MemberController.ChangeStatus`, `ExtendCard` ← `site.js` trên `Member/Details`.
6. **Lập phiếu mượn:** `BorrowingController.SearchMembers`, `CheckMember`, `SearchAvailableBooks`, `CheckBarcode` ← `loan-create.js`.
7. **Trả nhanh:** `ReturnsController.QuickReturn` ← script trong `Returns/Index.cshtml`.
8. **Danh sách phiếu nhập:** `AcquisitionController.Index` hỗ trợ trả partial khi XHR; hiện chưa thấy script client gọi nhánh này.

> Form POST thường, link mở trang in (`PrintLabels`, `PrintCard`, `PrintCards`) và redirect không được tính là AJAX.
