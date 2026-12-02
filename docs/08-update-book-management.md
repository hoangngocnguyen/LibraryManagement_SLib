# Kế Hoạch Cải Tiến Luồng Tạo, Cập Nhật Đầu Sách & Tích Hợp Tom Select

> **Mục tiêu:** Rút ngắn thời gian nhập liệu khi bổ sung đầu sách mới (Quick Create), tách biệt rõ ràng với màn hình Cập nhật thông tin đầy đủ (Full Edit), đồng thời chuẩn hóa toàn bộ danh sách chọn/lọc bằng **Tom Select** (đã thêm tại `wwwroot/lib/tom-select/`) để tìm kiếm nhanh tiếng Việt có dấu/không dấu, UX mượt và UI đồng bộ Bootstrap 5.

---

## I. Phân Tích Luồng Nghiệp Vụ & UX/UI Mới

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        LUỒNG QUẢN LÝ ĐẦU SÁCH MỚI                           │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  [Danh sách sách] ──("Bổ sung đầu sách")──▶ [Form Tạo Nhanh - Create.cshtml] │
│                                                    │                        │
│                   ┌────────────────────────────────┴──────────────────┐     │
│                   ▼                                                   ▼     │
│     [Lưu & Nhập tiếp sách mới]                        [Lưu & Tiếp tục cập nhật]
│     • Lưu DB, báo thành công                          • Lưu DB              │
│     • Giữ nguyên màn hình Create                      • Chuyển sang         │
│     • Reset form trống, focus Nhan đề                   /Book/Edit/{id}     │
│                                                               │             │
│                                                               ▼             │
│                                              [Form Cập Nhật Đầy Đủ - Edit]  │
│                                              • Đầy đủ trường + Ảnh bìa      │
│                                              • Tom Select NXB, Ngôn ngữ     │
│                                              • Tom Select Tác giả (+tạo mới)│
│                                              • Tom Select Thể loại (không   │
│                                                cho phép tạo nhanh)          │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 1.1. Màn hình Bổ sung đầu sách (Quick Create — `Views/Book/Create.cshtml`)
Thay vì dùng chung form nặng nề với `Edit.cshtml`, tách riêng `Create.cshtml` gọn nhẹ (single-column hoặc card căn giữa `col-lg-8 mx-auto`) giúp thủ thư nhập sách mới trong vài giây:
- **Trường hiển thị trên form Tạo nhanh:**
  1. **Nhan đề (`Title`)** *(Bắt buộc `*`, auto-focus khi mở trang)*
  2. **ISBN** *(Tùy chọn — hỗ trợ nhập/quét mã vạch ngay nếu có trên bìa để chống trùng sớm)*
  3. **Nhà xuất bản (`PublisherId`)** *(Tùy chọn — dùng Tom Select tìm nhanh)*
  4. **Ngôn ngữ (`LanguageId`)** *(Tùy chọn — dùng Tom Select tìm nhanh)*
  5. **Năm xuất bản (`PublicationYear`)** *(Tùy chọn)*
  6. **Số trang (`PageCount`)** *(Tùy chọn)*
- **Các thông tin chưa bắt buộc ở bước này** (chuyển sang bước Cập nhật): Tác giả, Thể loại, Nhan đề phụ, Lần xuất bản, Ảnh bìa, Tóm tắt.
- **Thao tác Lưu (Action Buttons):**
  - **Lưu & Tiếp tục cập nhật** *(nút phụ nổi bật `btn-outline-primary`, icon `bi-pencil-square`)*: Lưu dữ liệu -> chuyển ngay sang `/Book/Edit/{id}` để bổ sung Tác giả, Thể loại, Ảnh bìa,...
  - **Lưu & Nhập tiếp sách mới** *(nút chính `btn-primary`, icon `bi-plus-circle`)*: Lưu dữ liệu -> ở lại `/Book/Create` với form trống sạch, hiện alert thành công *(kèm tên sách vừa tạo + link "Xem / Sửa nhanh" trong thông báo nếu thủ thư đổi ý muốn quay lại sửa cuốn vừa nhập)*.
  - **Quay lại** *(nút `btn-secondary`)*: Về danh sách `/Book/Index`.

> **Lưu ý UX:** Đặt **1 thông báo gợi ý nhỏ (info note)** ở đầu form Create: *"Chế độ nhập nhanh: Bạn chỉ cần nhập Nhan đề và thông tin cơ bản. Tác giả, thể loại và ảnh bìa có thể bổ sung ngay sau khi lưu hoặc ở mục Chỉnh sửa."*

---

### 1.2. Màn hình Cập nhật đầu sách (Full Edit — `Views/Book/Edit.cshtml`)
Giữ bố cục 2 cột rõ ràng (`col-lg-8` thông tin văn bản + `col-lg-4` ảnh bìa & phân loại), nâng cấp toàn bộ select bằng **Tom Select**:
- **Thông tin cơ bản:** Nhan đề (`*`), Nhan đề phụ, ISBN, Nhà xuất bản (Tom Select single), Ngôn ngữ (Tom Select single), Năm xuất bản, Lần xuất bản, Số trang, Tóm tắt, Ảnh bìa (kèm khung preview).
- **Tác giả (`SelectedAuthorIds`):**
  - Thay thế widget `searchable-multi-select` tự viết hiện tại bằng **Tom Select Multi-Select** (plugin `remove_button`).
  - **Hiển thị đầy đủ các tác giả hiện tại** của đầu sách dưới dạng tag/chip có nút `×` gỡ nhanh.
  - **Tính năng Tạo nhanh Tác giả khi tìm không có:**
    - Trong trạng thái không tìm thấy kết quả (`no_results` / `option_create` của Tom Select), hiển thị nút/dòng bấm: `+ Thêm tác giả mới: "{từ khóa}"`.
    - Khi bấm -> gọi AJAX `POST /Author/QuickCreate` (kèm AntiForgeryToken) -> Backend kiểm tra trùng tên (nếu đã tồn tại nhưng đang ẩn hoặc trùng tên thì trả thông báo / chọn lại bản ghi hiện có) -> tạo mới vào DB -> trả JSON `{ authorId, authorName }` -> Tom Select tự động thêm option mới và **chọn luôn tác giả đó vào danh sách đang nhập** mà không reload trang hay làm mất dữ liệu các ô khác.
- **Thể loại (`SelectedCategoryIds`):**
  - Thay thế bằng **Tom Select Multi-Select** (`remove_button`).
  - **Không cho phép add nhanh (`create: false`)** — đảm bảo danh mục thể loại được quản lý chặt chẽ. Nếu tìm không thấy, chỉ hiển thị `"Không tìm thấy thể loại phù hợp"`.

---

### 1.3. Bộ lọc nâng cao tại Danh sách sách (`Views/Book/Index.cshtml`)
- Áp dụng **Tom Select Single-Select** (plugin `clear_button`) cho cả 4 ô lọc trong `#bookFilterModal`:
  - `#selCategoryId` (Thể loại)
  - `#selAuthorId` (Tác giả)
  - `#selPublisherId` (Nhà xuất bản)
  - `#selLanguageId` (Ngôn ngữ)
- Hỗ trợ gõ tìm kiếm **tiếng Việt có dấu & không dấu** (ví dụ gõ `"nguyen"` vẫn ra `"Nguyễn Nhật Ánh"`).
- Cập nhật `resetModalFilters()` để gọi `el.tomselect.clear(true)` đồng bộ cả UI lẫn giá trị `<select>`.

---

## II. Kế Hoạch Sửa Đổi Chi Tiết Theo Từng Tầng

### 1. Tầng Business Layer (`SLib23T1080015.BusinessLayer`)

#### 1.1. Cập nhật `BookService.cs`
- **`ValidateAsync(BookEditDto dto, int excludeId)`**:
  - Phân biệt rõ **Tạo mới (`excludeId == 0`)** và **Cập nhật (`excludeId > 0`)**:
    - Khi **Tạo mới (`excludeId == 0`)**: `SelectedAuthorIds` và `SelectedCategoryIds` **không bắt buộc** (cho phép danh sách rỗng; nếu có truyền thì vẫn validate ID hợp lệ).
    - Khi **Cập nhật (`excludeId > 0`)**: Giữ nguyên nghiệp vụ bắt buộc chọn ít nhất 1 Tác giả và 1 Thể loại để đảm bảo dữ liệu đầu sách hoàn chỉnh sau khi cập nhật (hoặc kiểm tra chặt như hiện tại).
  - Kiểm tra `BookRepository.AddAsync` & `InsertLinks`: Hiện đã hỗ trợ `authors` và `categories` rỗng (chạy vòng lặp 0 lần), không cần sửa DataLayer.

#### 1.2. Kiểm tra / Bổ sung ở `AuthorService.cs` (cho tạo nhanh)
- Kiểm tra hàm `AddAsync(Author author)` trong `AuthorService`:
  - Đã có kiểm tra rỗng, độ dài và trùng tên `AuthorName` -> có thể tái sử dụng trực tiếp cho endpoint tạo nhanh `QuickCreate`.
  - Xác nhận lại `AddAsync` trả về `int` (`AuthorId` vừa tạo) để controller trả về JSON cho Tom Select.

---

### 2. Tầng Controllers (`SLib23T1080015.WebApp/Controllers`)

#### 2.1. Cập nhật `BookController.cs`
- **`Create()` (GET):**
  - Load `Publishers` và `Languages` (chỉ load `Authors`/`Categories` nếu cần, giúp query nhẹ hơn).
  - Trả về view riêng `View("Create", new BookEditDto())` thay vì `View("Edit", ...)`.
- **`Create(BookEditDto data, string? submitAction)` (POST):**
  - Nếu `!ModelState.IsValid`: load lại options và `return View("Create", data)`.
  - Sau khi `var id = await bookService.AddAsync(data);`:
    - Nếu `submitAction == "save_and_edit"`:
      - `TempData["SuccessMessage"] = "Đã tạo đầu sách mới! Hãy bổ sung tác giả, thể loại và thông tin chi tiết.";`
      - `return RedirectToAction(nameof(Edit), new { id });`
    - Mặc định (`submitAction == "save_and_new"`):
      - `TempData["SuccessMessage"] = $"Đã thêm đầu sách \"{data.Title}\" thành công.";`
      - `TempData["LastCreatedBookId"] = id;` *(tùy chọn: hiện link "Chỉnh sửa cuốn vừa thêm" ngay trong thông báo để thuận tiện nếu bấm nhầm)*
      - `return RedirectToAction(nameof(Create));`
- **`Edit(int id)` (GET & POST):**
  - Giữ nguyên logic load đầy đủ Authors, Categories, Publishers, Languages.
  - Sau khi `UpdateAsync` thành công -> `RedirectToAction(nameof(Details), new { id })` như hiện tại.

#### 2.2. Bổ sung Endpoint tạo nhanh trong `AuthorController.cs`
- Thêm action **`QuickCreate`**:
  ```csharp
  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> QuickCreate([FromBody] QuickCreateAuthorDto request)
  ```
  - Nhận `{ authorName }`, validate qua `_authorService.AddAsync(new Author { AuthorName = request.AuthorName, IsActive = true })`.
  - Thành công: trả `Ok(new { id = newId, name = request.AuthorName.Trim() })`.
  - Lỗi nghiệp vụ (`BusinessException`): trả `BadRequest(new { message = ex.Message })`.

---

### 3. Tầng Layout, CSS & JS Dùng Chung (`SLib23T1080015.WebApp`)

> Hiện đã có 2 file trong `wwwroot/lib/tom-select/`:
> - `tom-select.complete.js`
> - `tom-select.default.min.css`

#### 3.1. Nhúng thư viện vào `Views/Shared/_Layout.cshtml`
- Trong `<head>` (trước `site.css` để `site.css` có thể override style):
  ```html
  <link rel="stylesheet" href="~/lib/tom-select/tom-select.default.min.css" />
  ```
- Trước `site.js`:
  ```html
  <script src="~/lib/tom-select/tom-select.complete.js"></script>
  ```

#### 3.2. Tùy chỉnh giao diện Tom Select chuẩn Bootstrap 5 trong `wwwroot/css/site.css`
Vì file CSS đang dùng là `tom-select.default.min.css` (chưa phải theme Bootstrap 5), cần bổ sung block CSS đồng bộ giao diện với `.form-control` / `.form-select`:
- Chiều cao tối thiểu `min-height: 38px` (khớp `.form-select` của Bootstrap 5.3).
- Bo góc `border-radius: var(--bs-border-radius)` (`0.375rem`), viền `1px solid var(--bs-border-color)`.
- Hiệu ứng `:focus` / `.focus` đồng bộ màu `#86b7fe` và `box-shadow: 0 0 0 0.25rem rgba(13, 110, 253, .25)`.
- Đặt `.ts-dropdown { z-index: 1065; }` để hiển thị nổi đúng trên Bootstrap Modal (`1055`).
- Giới hạn `.ts-dropdown-content { max-height: 220px; }` để không bị tràn chiều cao trên màn hình nhỏ / trong modal.
- Style badge/tag cho multi-select gọn gàng (`background: #e9ecef`, bo góc đẹp, nút `×` hover đổi màu đỏ nhẹ).

#### 3.3. Helper khởi tạo dùng chung trong `wwwroot/js/site.js`
Viết module `window.SLibSelect` để tái sử dụng nhất quán ở `Index`, `Create`, `Edit` (và các màn hình khác sau này):
1. **Hàm chuẩn hóa tiếng Việt `normalizeVietnamese(str)`**:
   - Dùng `str.normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/đ/g, "d").replace(/Đ/g, "D").toLowerCase()`
   - Dùng làm custom `score` trong Tom Select để tìm kiếm không dấu chính xác tuyệt đối.
2. **Hàm khởi tạo chung `initSearchableSelect(el, customOptions)`**:
   - Tự động gắn Tom Select cho `.js-searchable-select`.
   - Cấu hình mặc định:
     - `plugins`: `['clear_button']` cho single-select; `['remove_button']` cho multi-select.
     - `maxOptions: null` (hiển thị toàn bộ danh sách khi tìm kiếm, không bị cắt ở 50 mục mặc định của Tom Select).
     - Bản dịch tiếng Việt cho `no_results`: `"Không tìm thấy kết quả phù hợp"`.
     - Trong Bootstrap Modal: cấu hình hợp lý để gõ tìm được bình thường (không bị focus trap chặn).
3. **Hỗ trợ chế độ `data-quick-create-url="/Author/QuickCreate"`** riêng cho Tác giả:
   - Khi `data-quick-create-url` được khai báo trên `<select>`:
     - Trong `render.no_results`: hiển thị thông báo *"Không tìm thấy tác giả"* kèm nút bấm **`+ Thêm tác giả "{input}"`** (class `btn btn-sm btn-outline-primary w-100 mt-1`).
     - Khi user click nút (dùng `mousedown` / `click` chặn submit form cha):
       - Hiển thị trạng thái loading nhẹ trên nút.
       - Gửi `fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token }, body: JSON.stringify({ authorName: input }) })`.
       - Nếu thành công: `ts.addOption({ value: res.id, text: res.name })`, `ts.addItem(res.id)`, xóa ô gõ tìm kiếm, đóng hoặc giữ dropdown sẵn sàng chọn tiếp.
       - Nếu lỗi (trùng tên / lỗi mạng): hiển thị thông báo lỗi gọn ngay trong dropdown hoặc alert nhẹ, không mất dữ liệu form.

---

### 4. Tầng Views (`SLib23T1080015.WebApp/Views/Book/`)

#### 4.1. Tạo mới `Views/Book/Create.cshtml`
- Card gọn (`col-lg-8 mx-auto`), tiêu đề **"Bổ sung đầu sách (Nhập nhanh)"**.
- Các trường:
  - `Title` (`*`, autofocus)
  - `ISBN`
  - `PublisherId` (`.js-searchable-select`)
  - `LanguageId` (`.js-searchable-select`)
  - `PublicationYear`, `PageCount`
- Footer có 2 nút submit rõ ràng:
  - `<button type="submit" name="submitAction" value="save_and_edit" class="btn btn-outline-primary">...Lưu & Tiếp tục cập nhật</button>`
  - `<button type="submit" name="submitAction" value="save_and_new" class="btn btn-primary">...Lưu & Nhập tiếp sách mới</button>`
  - `<a asp-action="Index" class="btn btn-secondary">Quay lại</a>`

#### 4.2. Cập nhật `Views/Book/Edit.cshtml`
- Xóa toàn bộ markup `searchable-multi-select` cũ và khối JS tự viết (dòng 245–303).
- Thay bằng `<select asp-for="SelectedAuthorIds" multiple class="form-select js-searchable-select" data-quick-create-url="@Url.Action("QuickCreate", "Author")" data-placeholder="Tìm và chọn tác giả...">` (render `<option>` với `selected` dựa trên `Model.SelectedAuthorIds` để hiển thị đủ tác giả hiện tại).
- Thay Thể loại bằng `<select asp-for="SelectedCategoryIds" multiple class="form-select js-searchable-select" data-placeholder="Tìm và chọn thể loại...">` (không gắn `data-quick-create-url` -> không cho tạo nhanh).
- Gắn `.js-searchable-select` cho `PublisherId` và `LanguageId`.
- Giữ nguyên logic preview ảnh bìa (`CoverImageFile`).

#### 4.3. Cập nhật `Views/Book/Index.cshtml`
- Gắn class `.js-searchable-select` cho `#selCategoryId`, `#selAuthorId`, `#selPublisherId`, `#selLanguageId` trong `#bookFilterModal`.
- Cập nhật hàm `resetModalFilters()`:
  ```javascript
  [selCategory, selAuthor, selPublisher, selLanguage].forEach(el => {
      if (!el) return;
      if (el.tomselect) el.tomselect.clear(true);
      else el.value = '';
  });
  ```

---

## III. Checklist Triển Khai

- [x] **Bước 1 (Backend)**:
  - [x] Cập nhật `BookService.ValidateAsync` cho phép tạo mới không cần Tác giả/Thể loại (`excludeId == 0`).
  - [x] Cập nhật `BookController.Create` (GET/POST) hỗ trợ `Create.cshtml` và 2 chế độ `save_and_new` / `save_and_edit`.
  - [x] Bổ sung `AuthorController.QuickCreate` (POST JSON + AntiForgeryToken).
- [x] **Bước 2 (Layout, CSS & JS dùng chung)**:
  - [x] Nhúng `tom-select.default.min.css` và `tom-select.complete.js` vào `_Layout.cshtml`.
  - [x] Bổ sung CSS đồng bộ Tom Select với Bootstrap 5 + modal `z-index` trong `wwwroot/css/site.css`.
  - [x] Viết `SLibSelect` (tìm tiếng Việt không dấu + `no_results` quick create) trong `wwwroot/js/site.js`.
- [x] **Bước 3 (Views)**:
  - [x] Tạo `Views/Book/Create.cshtml` (Form tạo nhanh + 2 nút lưu).
  - [x] Cập nhật `Views/Book/Edit.cshtml` (Tom Select cho NXB, Ngôn ngữ, Tác giả + tạo nhanh, Thể loại không tạo nhanh).
  - [x] Cập nhật `Views/Book/Index.cshtml` (Tom Select cho 4 select bộ lọc nâng cao + cập nhật `resetModalFilters`).
- [ ] **Bước 4 (Kiểm thử)**:
  - [ ] Test tạo nhanh sách chỉ với Nhan đề -> bấm **Lưu & Nhập tiếp sách mới** (giữ trang Create, form trống).
  - [ ] Test tạo nhanh sách -> bấm **Lưu & Tiếp tục cập nhật** (chuyển sang Edit của sách vừa tạo).
  - [ ] Test màn hình Edit: hiển thị đúng tác giả/thể loại hiện tại; gõ tìm không dấu; tạo nhanh tác giả không có trong danh sách; kiểm tra thể loại không có nút tạo nhanh.
  - [ ] Test bộ lọc nâng cao ở `Book/Index`: tìm trong 4 select, chọn, áp dụng, đặt lại (`resetModalFilters`), xóa chip lọc.
