### (dã giải quyết)
Trả sách, ghi nhận trạng thái thì để ý:
Khi mượn hỏng, trung bình thì khi trả không được làm mới, tốt,... phải xử lý lui

## (Đã fix) nhập bản sao, nhập 1000 không được, truyền dữ liệu trên url,
- nhập 1000 -> nó chỉ nhận 490 cuốn
độ dài tối đa url -> nên xử lý cách truyền khác, trong xử lý đầu sách. (truyền trong body)

### (đã fix) sách bấm mượn vượt quá thì phải tắt cái modal đi, để có thể thấy lỗi, hiện tại đã hiển thị lỗi và chặn thêm.


### Cấu hình hệ thống
Thêm cấu hình cho hệ thống: trang cấu hình
+ cho phép mượn nhiều quyền của 1 đầu sách:
+ số lượng bản sách nhập được tối đa 1 phiếu nhập cho mỗi đầu sách.
+ ... các cấu hình khác.



### check ISBN có tồn tại không, api để check khi nhập đầu sao
(Khoan hẳn làm), vì hiện tại một số đầu sách, ISBN không xuất hiện trên api. Tra không ra.


### bảng, nên fixed stick cái tiêu đề bảng.


### trang return đang trả theo trình tự nào á, nên trả theo trình tự thời gian mượn từ loan
theo thời gian trả. sắp đến hạn trả xuất hiện trước

