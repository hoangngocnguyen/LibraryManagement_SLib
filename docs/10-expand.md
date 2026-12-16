## (Đã xử lý) Note các tính năng mở rộng sau này.

để ý việc nhập ngày, xử lý ngày giữa client và server/ input date là nguy hiểm. nên thống nhất 1 kiểu nhập. (input date tùy thuộc theo format của máy tính người đang dùng, text và dùng js datepicker,,, thư viện để xử lý. tuân theo quy định của server. )

phân cách thập phân, để ý input type = number -> dùng text thôi.


## Thông tin độc giả nên hiển thị cái thông tin của loại độc giả như các thông số mượn tối đa,...số lần gia hạn,... gọn gàng.



## Lập phiếu
Lập trước, lưu nháp, lấy sách, hoàn tất phiếu.
Gọi là xử lý hàng đợi, để giải quyết vấn đề độc giả chờ thủ thư đi lấy or độc giả đi lấy. Các độc giả khác phải chờ thủ thư hoàn thiện lập phiếu cho từng người, quét sách,...

Nhưng mà hiện tại cũng tốt, vì hiện tại: có sách mới cho mượn và lập, chứ tạo ra rồi phải thêm thao tác hủy nữa rất cực.

Note:
Luồng  "Tạo nháp theo đầu sách --> Đi lấy bản sao --> Hoàn tất phiếu" đúng với bài toán thư viện lớn có kho đóng (như Thư viện Quốc gia hay thư viện đại học lớn nơi độc giả ngồi ngoài sảnh đặt yêu cầu qua máy trạm, nhân viên kho chạy vào lấy sách mang ra quầy). Nhưng chi phí lớn
+ Thêm status ở Loan, BookCopy


## Trả sách
Có reset số lượt gia hạn sách???, Khi nào thì reset
=> Web đang gia hạn theo Loan Item (có bảng LoanRenewals...)

