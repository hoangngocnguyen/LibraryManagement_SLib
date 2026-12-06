- đầu sách filter sort ở backend
- bản sao sách filter sort ở frontend (vì lấy hết danh sách)

### Cơ chế highlight tìm kiếm
Cơ chế highlight hoạt động theo 3 bước ngắn gọn ở tầng View + JS:

Đánh dấu vùng cần tô (_BookListTable.cshtml):

Gắn thuộc tính data-highlight-target vào đúng 3 cột có tham gia tìm kiếm SQL: Nhan đề, ISBN, và Tác giả.

Tách & bọc thẻ <mark> an toàn (Index.cshtml):

Lấy chữ gốc (textContent) của từng thẻ có data-highlight-target, tìm vị trí khớp với từ khóa (không phân biệt hoa/thường; nếu không khớp trực tiếp thì tự chuyển sang so khớp không dấu tiếng Việt dựa trên indexMap để ánh xạ ngược về đúng vị trí ký tự có dấu trên chuỗi gốc).
Dùng document.createTextNode + document.createElement('mark') thay vì innerHTML để vừa tô nền vàng đoạn khớp, vừa chống XSS 100%.

Thời điểm kích hoạt:

Chạy tự động ở 2 thời điểm: ngay khi tải trang lần đầu (DOMContentLoaded, nếu URL đã có ?SearchKeyword=...) và ngay sau mỗi lần tìm kiếm tức thời / chuyển trang bằng AJAX (fetchBookList()).


### vấn đề nhập sách theo lô khi sách mới chưa có trong danh mục
Tuy nhiên, trong thực tế làm việc tại thư viện, nếu bắt thủ thư đang gõ dở phiếu nhập lô 20 cuốn sách mà gặp 3 cuốn mới lại phải thoát ra ngoài → mở trang Tạo đầu sách → nhập xong → quay lại trang Nhập lô tìm lại thì cực kỳ mất thời gian và gián đoạn thao tác.
