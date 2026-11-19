# Quy ước View và validation

- View dùng Bootstrap 5 và AdminLTE sẵn có; nút thao tác dùng Bootstrap Icons như các màn Author. Giữ bố cục danh sách tìm kiếm, nút thêm, bảng và nút sửa/xóa thống nhất.
- Form dùng `asp-for`, `asp-validation-for`, `asp-validation-summary="ModelOnly"`, nhãn tiếng Việt, `maxlength` khớp giới hạn dữ liệu, token chống giả mạo và nút Lưu/Quay lại.
- DTO dùng DataAnnotations để báo lỗi cơ bản ở client/server. Service vẫn kiểm tra đầy đủ quy tắc nghiệp vụ và ném `BusinessException(message, field)`; controller kiểm tra `ModelState`, bắt lỗi nghiệp vụ và gắn lỗi đúng trường bằng `AddModelError` hoặc `AddBusinessError`.
- Thành công thì dùng `TempData["SuccessMessage"]` rồi redirect; lỗi thao tác trên danh sách dùng `TempData["ErrorMessage"]`. Không đưa kiểm tra nghiệp vụ vào JavaScript.
- Dùng tiếng Việt nhất quán, ngày `dd/MM/yyyy`, hiển thị trạng thái bằng badge và xác nhận trước thao tác đổi trạng thái/xóa.
