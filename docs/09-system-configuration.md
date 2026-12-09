### Cấu hình hệ thống
Thêm cấu hình cho hệ thống: trang cấu hình
+ cho phép mượn nhiều quyền của 1 đầu sách:
+ số lượng bản sách nhập được tối đa 1 phiếu nhập cho mỗi đầu sách.
+ ... các cấu hình khác.

1. Bổ sung quyền mượn trùng đầu sách theo Loại bạn đọc (MemberTypes)
Database: Thêm cột AllowDuplicateBook BIT NOT NULL DEFAULT 0 vào bảng dbo.MemberTypes (mặc định tắt, bật riêng cho nhóm ưu tiên như Giảng viên).

Backend (Model / Repository): Cập nhật thuộc tính AllowDuplicateBook trong Entity, DTO và các câu truy vấn SELECT / INSERT / UPDATE.

Giao diện Quản lý Loại bạn đọc:

Thêm nút gạt (form-switch) cho phép mượn nhiều bản sao cùng đầu sách trong form Tạo / Sửa.

Thêm cột trạng thái tối giản bên cạnh cột Gia hạn tối đa trên bảng danh sách.

Nghiệp vụ Lập phiếu mượn (BorrowingService): Nếu AllowDuplicateBook == false, chặn cả 2 trường hợp: quét trùng 2 cuốn cùng BookId trên phiếu mới và mượn thêm cuốn thuộc đầu sách độc giả đang giữ chưa trả.

2. Xây dựng trang Cấu hình hệ thống chung (SystemSettings)
Database: Tạo bảng dbo.SystemSettings theo cấu trúc Key – Value – DataType – Category – DisplayName – Description kèm dữ liệu khởi tạo mặc định.

Danh mục tham số vận hành chung:

Nhập kho: Số lượng bản sao nhập tối đa cho mỗi đầu sách trên 1 phiếu nhập (Acquisition.MaxQuantityPerItem, mặc định 2000), số đầu sách tối đa trên 1 phiếu (Acquisition.MaxItemsPerBatch).

Lưu thông chung: Số ngày cộng thêm mỗi lần gia hạn (Loan.RenewalDays), chặn mượn mới khi độc giả đang có sách quá hạn (Loan.BlockBorrowWhenOverdue).

Thẻ & Hệ thống: Thời hạn hiệu lực mặc định khi cấp thẻ (Member.DefaultCardValidityMonths), tên thư viện hiển thị khi in thẻ/phiếu (System.LibraryName).

Service & Cache (SystemSettingService): Đọc cấu hình qua IMemoryCache kèm giá trị dự phòng (fallback) an toàn; xóa cache ngay khi Admin lưu thay đổi.

Giao diện Quản trị (SystemSettings/Index): Phân quyền chỉ Admin truy cập, chia nhóm hiển thị, tự động render Switch / Input theo DataType và lưu vết người/thời gian cập nhật.

Đấu nối hệ thống: Thay thế hằng số 2000 ở AcquisitionBatchService + Receive.cshtml và áp dụng các quy tắc lưu thông chung vào BorrowingService.1. Bổ sung quyền mượn trùng đầu sách theo Loại bạn đọc (MemberTypes)
Database: Thêm cột AllowDuplicateBook BIT NOT NULL DEFAULT 0 vào bảng dbo.MemberTypes (mặc định tắt, bật riêng cho nhóm ưu tiên như Giảng viên).

Backend (Model / Repository): Cập nhật thuộc tính AllowDuplicateBook trong Entity, DTO và các câu truy vấn SELECT / INSERT / UPDATE.

Giao diện Quản lý Loại bạn đọc:

Thêm nút gạt (form-switch) cho phép mượn nhiều bản sao cùng đầu sách trong form Tạo / Sửa.

Thêm cột trạng thái tối giản bên cạnh cột Gia hạn tối đa trên bảng danh sách.

Nghiệp vụ Lập phiếu mượn (BorrowingService): Nếu AllowDuplicateBook == false, chặn cả 2 trường hợp: quét trùng 2 cuốn cùng BookId trên phiếu mới và mượn thêm cuốn thuộc đầu sách độc giả đang giữ chưa trả.

2. Xây dựng trang Cấu hình hệ thống chung (SystemSettings)
Database: Tạo bảng dbo.SystemSettings theo cấu trúc Key – Value – DataType – Category – DisplayName – Description kèm dữ liệu khởi tạo mặc định.

Danh mục tham số vận hành chung:

Nhập kho: Số lượng bản sao nhập tối đa cho mỗi đầu sách trên 1 phiếu nhập (Acquisition.MaxQuantityPerItem, mặc định 2000), số đầu sách tối đa trên 1 phiếu (Acquisition.MaxItemsPerBatch).

Lưu thông chung: Số ngày cộng thêm mỗi lần gia hạn (Loan.RenewalDays), chặn mượn mới khi độc giả đang có sách quá hạn (Loan.BlockBorrowWhenOverdue).

Thẻ & Hệ thống: Thời hạn hiệu lực mặc định khi cấp thẻ (Member.DefaultCardValidityMonths), tên thư viện hiển thị khi in thẻ/phiếu (System.LibraryName).

Service & Cache (SystemSettingService): Đọc cấu hình qua IMemoryCache kèm giá trị dự phòng (fallback) an toàn; xóa cache ngay khi Admin lưu thay đổi.

Giao diện Quản trị (SystemSettings/Index): Phân quyền chỉ Admin truy cập, chia nhóm hiển thị, tự động render Switch / Input theo DataType và lưu vết người/thời gian cập nhật.

Đấu nối hệ thống: Thay thế hằng số 2000 ở AcquisitionBatchService + Receive.cshtml và áp dụng các quy tắc lưu thông chung vào BorrowingService.