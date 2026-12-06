(() => {
  // Nhanh chóng đưa focus tới trường lỗi đầu tiên trên các form quản trị.
  const invalid = document.querySelector(
    ".input-validation-error, .validation-summary-errors:not(:empty)",
  );
  if (invalid && invalid.matches("input, select, textarea")) invalid.focus();

  const copyConfig = window.bookCopyManagement;
  if (copyConfig) {
    const token = document.querySelector(
      '#bookCopyToken input[name="__RequestVerificationToken"]',
    )?.value;
    const message = document.getElementById("bookCopyMessage");
    document.querySelectorAll("[data-copy-save]").forEach((button) =>
      button.addEventListener("click", async () => {
        const row = button.closest("[data-book-copy-row]");
        button.disabled = true;
        try {
          const response = await fetch(copyConfig.updateUrl, {
            method: "POST",
            headers: {
              "Content-Type": "application/json",
              RequestVerificationToken: token,
            },
            body: JSON.stringify({
              bookCopyId: Number(row.dataset.id),
              locationId: row.querySelector("[data-location]").value || null,
              copyCondition: row.querySelector("[data-condition]").value,
              copyStatus: row.querySelector("[data-status]").value,
            }),
          });
          const result = await response.json();
          message.textContent = result.message || "Không thể cập nhật bản sao.";
          message.className = `alert alert-${response.ok ? "success" : "danger"} mt-3`;
        } catch {
          message.textContent = "Không thể kết nối để cập nhật bản sao.";
          message.className = "alert alert-danger mt-3";
        } finally {
          button.disabled = false;
        }
      }),
    );
  }

  const config = window.memberManagement;
  if (!config) return;
  const token = document.querySelector(
    '#memberToken input[name="__RequestVerificationToken"]',
  )?.value;
  const message = document.getElementById("memberMessage");
  const showMessage = (text, success) => {
    message.textContent = text;
    message.className = `alert alert-${success ? "success" : "danger"}`;
    message.scrollIntoView({ behavior: "smooth", block: "center" });
  };
  const post = async (url, data) => {
    const response = await fetch(url, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        RequestVerificationToken: token,
      },
      body: JSON.stringify(data),
    });
    const result = await response.json();
    if (!response.ok)
      throw new Error(result.message || "Không thể hoàn tất thao tác.");
    return result;
  };
  document.querySelectorAll("[data-member-status]").forEach((button) =>
    button.addEventListener("click", async () => {
      const status = button.dataset.memberStatus;
      const reason =
        status === "Suspended"
          ? document.getElementById("suspendReason").value.trim()
          : null;
      if (status === "Closed" && !confirm("Đóng thẻ độc giả này?")) return;
      button.disabled = true;
      try {
        const result = await post(config.changeUrl, {
          memberId: config.memberId,
          status,
          reason,
        });
        showMessage(result.message, true);
        window.setTimeout(() => window.location.reload(), 650);
      } catch (error) {
        showMessage(error.message, false);
        button.disabled = false;
      }
    }),
  );
  const months = document.getElementById("extendMonths");
  if (!months) return;
  const date = document.getElementById("extendDate");
  document.querySelectorAll('[name="extendMode"]').forEach((radio) =>
    radio.addEventListener("change", () => {
      const useDate = document.getElementById("modeDate").checked;
      date.disabled = !useDate;
      months.disabled = useDate;
    }),
  );
  document
    .getElementById("extendSubmit")
    .addEventListener("click", async (event) => {
      const button = event.currentTarget;
      button.disabled = true;
      try {
        const useDate = document.getElementById("modeDate").checked;
        const result = await post(config.extendUrl, {
          memberId: config.memberId,
          months: useDate ? null : Number(months.value),
          newExpiredAt: useDate ? date.value : null,
        });
        showMessage(result.message, true);
        document.getElementById("expiryDisplay").textContent =
          result.displayDate;
        window.setTimeout(() => window.location.reload(), 650);
      } catch (error) {
        showMessage(error.message, false);
        button.disabled = false;
      }
    });
})();

// ===== Helper dùng chung cho Tom Select (tìm kiếm tiếng Việt không dấu + tạo nhanh) =====
window.SLibSelect = (() => {
  const normalizeVietnamese = (str) =>
    (str || "")
      .toString()
      .normalize("NFD")
      .replace(/[\u0300-\u036f]/g, "")
      .replace(/đ/g, "d")
      .replace(/Đ/g, "D")
      .toLowerCase()
      .trim();

  function initElement(el) {
    if (!el || el.tomselect || typeof TomSelect === "undefined") return null;

    const isMultiple = el.multiple;
    const quickCreateUrl = el.dataset.quickCreateUrl || "";
    const quickCreateLabel = el.dataset.quickCreateLabel || "Thêm mới";
    const searchUrl = el.dataset.searchUrl || "";
    const placeholder =
      el.dataset.placeholder || el.getAttribute("placeholder") || "-- Chọn --";

    const plugins = isMultiple
      ? { remove_button: { title: "Bỏ chọn" } }
      : { clear_button: { title: "Xóa lựa chọn" } };

    let instance = null;

    const options = {
      plugins,
      placeholder,
      allowEmptyOption: !isMultiple,
      maxOptions: null,
      loadThrottle: 300,
      shouldLoad: (query) => !searchUrl || query.trim().length >= 2,
      load: searchUrl
        ? (query, callback) => {
            fetch(`${searchUrl}?q=${encodeURIComponent(query.trim())}`)
              .then((response) =>
                response.ok ? response.json() : Promise.reject(),
              )
              .then((items) =>
                callback(
                  items.map((item) => ({
                    value: String(item.id),
                    text: `${item.title}${item.isbn ? ` — ${item.isbn}` : ""}`,
                  })),
                ),
              )
              .catch(() => callback());
          }
        : undefined,
      closeAfterSelect: !isMultiple,
      hidePlaceholder: true,
      onItemAdd() {
        // Reset chuỗi tìm kiếm ngay sau khi chọn tag ở multi-select
        this.setTextboxValue("");
        this.refreshOptions(false);
      },
      score: (search) => {
        const normalizedQuery = normalizeVietnamese(search);
        return (item) => {
          if (!normalizedQuery) return 1;
          const text = normalizeVietnamese(item.text);
          if (text === normalizedQuery) return 1;
          if (text.startsWith(normalizedQuery)) return 0.9;
          return text.includes(normalizedQuery) ? 0.6 : 0;
        };
      },
      render: {
        no_results: (data, escape) => {
          const inputVal = (data.input || "").trim();
          const normInput = normalizeVietnamese(inputVal);

          // Kiểm tra xem tên vừa gõ có trùng với option đã tồn tại (kể cả option đã được chọn) không
          const existingOption =
            instance && normInput
              ? Object.values(instance.options).find(
                  (opt) =>
                    opt.value !== "" &&
                    normalizeVietnamese(opt.text) === normInput,
                )
              : null;

          if (
            existingOption &&
            instance.items.includes(String(existingOption.value))
          ) {
            return `<div class="no-results text-muted">
                            "<strong>${escape(existingOption.text)}</strong>" đã được chọn ở trên.
                        </div>`;
          }

          if (quickCreateUrl && inputVal.length > 0 && !existingOption) {
            return `<div class="no-results">
                            <div class="mb-2">Không tìm thấy "<strong>${escape(inputVal)}</strong>"</div>
                            <button type="button" class="btn btn-sm btn-outline-primary w-100" data-ts-quick-create="${escape(inputVal)}">
                                <i class="bi bi-plus-circle me-1"></i>${escape(quickCreateLabel)}: "${escape(inputVal)}"
                            </button>
                            <div class="text-danger small mt-1 d-none" data-ts-quick-error></div>
                        </div>`;
          }
          return '<div class="no-results">Không tìm thấy kết quả phù hợp</div>';
        },
      },
    };

    // Lưu lại các giá trị đã được chọn sẵn từ server (vd: ?bookId=16) trước khi TomSelect khởi tạo
    const preselected = [...el.selectedOptions]
      .filter((opt) => opt.value !== "")
      .map((opt) => ({
        value: String(opt.value),
        text: opt.textContent.trim(),
      }));

    instance = new TomSelect(el, options);
    // Loại bỏ class Bootstrap form-select/form-control trên wrapper để tránh lồng 2 khung viền & 2 mũi tên
    instance.wrapper.classList.remove("form-select", "form-control");
    
    if (preselected.length > 0) {
      preselected.forEach((item) => instance.addOption(item));
      instance.setValue(
        isMultiple ? preselected.map((x) => x.value) : preselected[0].value,
        true,
      );
    }
    // Xử lý bấm nút tạo nhanh trong dropdown (chặn sự kiện mousedown để không làm mất focus / đóng dropdown trước khi gọi API)
    if (quickCreateUrl) {
      instance.dropdown.addEventListener("mousedown", async (e) => {
        const btn = e.target.closest("[data-ts-quick-create]");
        if (!btn) return;

        e.preventDefault();
        e.stopPropagation();

        const name = btn.dataset.tsQuickCreate?.trim();
        if (!name || btn.disabled) return;

        const errorBox = btn.parentElement.querySelector(
          "[data-ts-quick-error]",
        );
        const form = el.closest("form");
        const token =
          form?.querySelector('input[name="__RequestVerificationToken"]')
            ?.value ||
          document.querySelector('input[name="__RequestVerificationToken"]')
            ?.value ||
          "";

        btn.disabled = true;
        const originalHtml = btn.innerHTML;
        btn.innerHTML =
          '<span class="spinner-border spinner-border-sm me-1"></span>Đang thêm...';
        if (errorBox) errorBox.classList.add("d-none");

        try {
          const response = await fetch(quickCreateUrl, {
            method: "POST",
            headers: {
              "Content-Type": "application/json",
              RequestVerificationToken: token,
            },
            body: JSON.stringify({ authorName: name }),
          });
          const result = await response.json();
          if (!response.ok) {
            throw new Error(result.message || "Không thể tạo mới.");
          }

          const newVal = String(result.id);
          instance.addOption({ value: newVal, text: result.name });
          instance.addItem(newVal);
          instance.setTextboxValue("");
          instance.refreshOptions(false);
        } catch (err) {
          btn.disabled = false;
          btn.innerHTML = originalHtml;
          if (errorBox) {
            errorBox.textContent = err.message || "Có lỗi xảy ra khi thêm mới.";
            errorBox.classList.remove("d-none");
          }
        }
      });
    }

    return instance;
  }

  function initAll(root = document) {
    root.querySelectorAll("select.js-searchable-select").forEach(initElement);
  }

  document.addEventListener("DOMContentLoaded", () => initAll());

  return { initAll, initElement, normalizeVietnamese };
})();
