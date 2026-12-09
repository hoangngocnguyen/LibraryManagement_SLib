(() => {
    const config = window.receiptConfig;
    const lines = document.getElementById("receiptLines");
    const form = document.getElementById("receiptForm");
    const quickBookModalEl = document.getElementById("quickBookModal");
    let activeLine = null;

    function formatVndNumber(num) {
        if (num === null || num === undefined || num === "") return "";
        return Number(num).toLocaleString("vi-VN");
    }

    function recalculateTotals() {
        let totalQty = 0;
        let totalAmount = 0;

        lines?.querySelectorAll(".receipt-line").forEach(row => {
            const qty = parseInt(row.querySelector(".line-qty")?.value || "0", 10) || 0;
            const price = parseFloat(row.querySelector(".line-price")?.value || "0") || 0;
            const subtotal = qty * price;

            totalQty += qty;
            totalAmount += subtotal;

            const subEl = row.querySelector(".line-subtotal");
            if (subEl) subEl.textContent = `${formatVndNumber(subtotal)} ₫`;
        });

        const totalQtyEl = document.getElementById("receiptTotalQty");
        const totalAmtEl = document.getElementById("receiptTotalAmount");
        if (totalQtyEl) totalQtyEl.textContent = formatVndNumber(totalQty);
        if (totalAmtEl) totalAmtEl.textContent = `${formatVndNumber(totalAmount)} ₫`;
    }

    const rowMarkup = (index) => `
        <div class="receipt-line border rounded p-3 mb-3 bg-body-tertiary bg-opacity-25" data-index="${index}">
            <div class="d-flex justify-content-between align-items-center mb-2 pb-2 border-bottom">
                <span class="fw-semibold text-secondary small text-uppercase">
                    Dòng #<span class="line-number">${index + 1}</span>
                </span>
                <div class="d-flex align-items-center gap-3">
                    <span class="small text-muted">
                        Thành tiền: <strong class="text-dark line-subtotal">0 ₫</strong>
                    </span>
                    <button type="button" class="btn btn-sm btn-outline-danger remove-line" title="Xóa dòng này">
                        <i class="bi bi-trash"></i>
                    </button>
                </div>
            </div>

            <div class="row g-3 align-items-start">
                <div class="col-12 col-xl-4">
                    <label class="form-label">Đầu sách <span class="text-danger">*</span></label>
                    <select class="form-select js-searchable-select receipt-book-select"
                            data-search-url="${config.findBooksUrl}"
                            data-placeholder="Tìm theo nhan đề hoặc ISBN...">
                        <option value="">Tìm theo nhan đề hoặc ISBN...</option>
                    </select>
                </div>

                <div class="col-6 col-sm-3 col-xl-2">
                    <label class="form-label">Số lượng <span class="text-danger">*</span></label>
                    <input class="form-control text-end line-qty"
                           type="number"
                           min="1"
                           max="${config.maxQuantityPerItem}"
                           value="1"
                           required
                           data-name="Quantity" />
                </div>

                <div class="col-6 col-sm-4 col-xl-2">
                    <label class="form-label">Đơn giá / cuốn</label>
                    <div class="input-group">
                        <input type="text"
                               inputmode="numeric"
                               class="form-control text-end fw-normal js-currency-display"
                               placeholder="85.000" />
                        <span class="input-group-text">₫</span>
                        <input type="hidden"
                               class="js-currency-value line-price"
                               data-name="UnitPrice" />
                    </div>
                </div>

                <div class="col-6 col-sm-5 col-xl-2">
                    <label class="form-label">Tình trạng</label>
                    <select class="form-select" data-name="CopyCondition">
                        <option value="New">Mới</option>
                        <option value="Good" selected>Tốt</option>
                        <option value="Fair">Trung bình</option>
                        <option value="Damaged">Hỏng</option>
                    </select>
                </div>

                <div class="col-6 col-xl-2">
                    <label class="form-label">Vị trí lưu trữ</label>
                    <select class="form-select" data-name="LocationId">
                        ${window.receiptLocations}
                    </select>
                </div>
            </div>
        </div>`;

    function initBookSelect(row) {
        const select = row.querySelector(".receipt-book-select");
        if (!select) return;

        if (window.SLibSelect && !select.tomselect) {
            window.SLibSelect.initElement(select);
        }
    }

    // Tom Select and the underlying <select> normally stay in sync, but use
    // either value so a selected book is not treated as missing if one lags.
    function getBookValue(select) {
        if (!select) return "";

        const tomSelect = select.tomselect;
        const candidates = [
            ...(Array.isArray(tomSelect?.items) ? tomSelect.items : []),
            tomSelect?.getValue?.(),
            select.value,
            select.selectedOptions?.[0]?.value,
            // The selected chip is the state the user can actually see.
            tomSelect?.control?.querySelector?.(".item[data-value]")?.dataset.value
        ];
        const value = candidates.find(candidate => candidate !== null && candidate !== undefined && String(candidate).trim() !== "") || "";
        return Array.isArray(value) ? String(value[0] || "") : String(value);
    }

    function reindex() {
        [...lines.querySelectorAll(".receipt-line")].forEach((row, index) => {
            row.dataset.index = index;
            row.querySelector(".line-number").textContent = index + 1;
            row.querySelector(".receipt-book-select").name = `Items[${index}].BookId`;
            row.querySelectorAll("[data-name]").forEach(el => {
                el.name = `Items[${index}].${el.dataset.name}`;
            });
        });
    }

    // Thêm dòng mới
    document.getElementById("addReceiptLine")?.addEventListener("click", () => {
        const index = lines.querySelectorAll(".receipt-line").length;
        if (index >= Number(config.maxItemsPerBatch || 100)) {
            window.alert(`Phiếu nhập tối đa ${config.maxItemsPerBatch} đầu sách.`);
            return;
        }
        lines.insertAdjacentHTML("beforeend", rowMarkup(index));
        const row = lines.lastElementChild;
        initBookSelect(row);
        reindex();
        recalculateTotals();
    });

    // Khi mở Modal tạo nhanh đầu sách: khởi tạo TomSelect bên trong modal & xác định dòng nhận sách mới
    quickBookModalEl?.addEventListener("show.bs.modal", () => {
        document.getElementById("quickBookError")?.classList.add("d-none");

        if (!activeLine || !document.body.contains(activeLine)) {
            const allRows = [...lines.querySelectorAll(".receipt-line")];
            activeLine = allRows.find(r => {
                const sel = r.querySelector(".receipt-book-select");
                return !getBookValue(sel);
            }) || allRows[allRows.length - 1];
        }
    });

    // Xử lý click xóa dòng hoặc mở modal từ dòng
    lines?.addEventListener("click", event => {
        const row = event.target.closest(".receipt-line");
        if (!row) return;

        if (event.target.closest(".remove-line")) {
            if (lines.querySelectorAll(".receipt-line").length > 1) {
                row.querySelector(".receipt-book-select")?.tomselect?.destroy();
                row.remove();
                reindex();
                recalculateTotals();
            }
        }

        if (event.target.closest(".quick-create-trigger")) {
            activeLine = row;
            const titleInput = document.querySelector("#quickBookForm [name='Title']");
            if (titleInput) {
                titleInput.value = row.querySelector(".receipt-book-select")?.tomselect?.getTextboxValue?.() || "";
            }
            bootstrap.Modal.getOrCreateInstance(quickBookModalEl).show();
        }
    });

    // Format tiền Việt & cập nhật tổng tự động khi gõ số lượng / đơn giá
    lines?.addEventListener("input", event => {
        if (event.target.classList.contains("js-currency-display")) {
            const rawDigits = event.target.value.replace(/\D/g, "");
            const hiddenInput = event.target.closest(".input-group")?.querySelector(".js-currency-value");

            if (rawDigits === "") {
                event.target.value = "";
                if (hiddenInput) hiddenInput.value = "";
            } else {
                const numericVal = parseInt(rawDigits, 10);
                event.target.value = formatVndNumber(numericVal);
                if (hiddenInput) hiddenInput.value = numericVal;
            }
            recalculateTotals();
        }

        if (event.target.classList.contains("line-qty")) {
            recalculateTotals();
        }
    });

    // Submit form tạo nhanh đầu sách
    document.getElementById("quickBookForm")?.addEventListener("submit", async event => {
        event.preventDefault();
        const quickForm = event.currentTarget;
        const errorBox = document.getElementById("quickBookError");
        errorBox.classList.add("d-none");

        try {
            const response = await fetch(config.quickCreateUrl, {
                method: "POST",
                body: new FormData(quickForm),
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            const result = await response.json();
            if (!response.ok) throw new Error(result.message || "Không thể tạo đầu sách.");

            if (activeLine) {
                const select = activeLine.querySelector(".receipt-book-select");
                const value = String(result.id);
                select?.tomselect?.addOption({
                    value,
                    text: `${result.title}${result.isbn ? ` — ${result.isbn}` : ""}`
                });
                select?.tomselect?.addItem(value);
                if (select) select.value = value;
            }

            quickForm.reset();
            quickForm.querySelectorAll(".js-searchable-select").forEach(sel => sel.tomselect?.clear());
            activeLine = null;
            bootstrap.Modal.getInstance(quickBookModalEl).hide();
        } catch (error) {
            errorBox.textContent = error.message;
            errorBox.classList.remove("d-none");
        }
    });

    // Validate trước khi lưu phiếu
    form?.addEventListener("submit", event => {
        // Only validate controls that belong to a submitted form field. An
        // unnamed duplicate in the DOM is not an acquisition line.
        const selects = [...lines.querySelectorAll(".receipt-book-select")]
            .filter(select => select.name);

        const missingBook = selects.some(select => {
            const value = getBookValue(select);
            if (value) {
                const hasOption = [...select.options].some(option => option.value === value);
                if (!hasOption) {
                    select.add(new Option(value, value, true, true));
                }
                // Keep the submitted native control and Tom Select state aligned.
                select.value = value;
                if (select.tomselect && select.tomselect.getValue() !== value) {
                    select.tomselect.setValue(value, true);
                }
            }
            return !value;
        });

        if (missingBook) {
            event.preventDefault();
            alert("Vui lòng chọn đầu sách cho mọi dòng nhập.");
        }
    });

    window.receiptLocations = document.querySelector("#receiptLines select[name$='.LocationId']")?.innerHTML
        ?? '<option value="">-- Chọn kệ --</option>';

    lines?.querySelectorAll(".receipt-line").forEach(initBookSelect);
    reindex();
    recalculateTotals();
})();
