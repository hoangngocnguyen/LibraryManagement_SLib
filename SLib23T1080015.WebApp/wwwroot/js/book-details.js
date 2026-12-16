(() => {
  const config = window.bookDetailsConfig;
  if (!config) return;

  const bookId = config.bookId;
  const token =
    document.querySelector(
      '#bookCopyToken input[name="__RequestVerificationToken"]',
    )?.value || "";

  // 1. Format tiền Việt Nam (123.000) trong Modal nhập bản sao
  const displayInput = document.getElementById("acquisitionPriceDisplay");
  const valueInput = document.getElementById("acquisitionPriceValue");
  if (displayInput && valueInput) {
    const syncPrice = () => {
      const digits = displayInput.value.replace(/\D/g, "");
      if (!digits) {
        displayInput.value = "";
        valueInput.value = "";
        return;
      }
      displayInput.value = Number(digits).toLocaleString("vi-VN");
      valueInput.value = digits;
    };
    displayInput.addEventListener("input", syncPrice);
    displayInput.addEventListener("blur", syncPrice);
  }

  // 2. Lọc client-side + Highlight Barcode + Bulk Selection
  const rows = Array.from(
    document.querySelectorAll("#copyTableBody [data-copy-row]"),
  );
  const filterCondition = document.getElementById("filterCopyCondition");
  const filterStatus = document.getElementById("filterCopyStatus");
  const filterLocation = document.getElementById("filterCopyLocation");
  const filterBarcode = document.getElementById("filterCopyBarcode");
  const filterBatch = document.getElementById("filterCopyBatch");
  const copyCountInfo = document.getElementById("copyCountInfo");
  const selectAll = document.getElementById("chkSelectAllCopies");
  const bulkBar = document.getElementById("bulkActionBar");
  const selectedCountEl = document.getElementById("selectedCopyCount");
  const btnClearSelection = document.getElementById("btnClearCopySelection");
  const msgBox = document.getElementById("bulkCopyMessage");
  const btnEditSelectedBatch = document.getElementById("btnEditSelectedBatch");

  // Render barcode có bôi highlight đoạn khớp từ khóa (dùng DOM API an toàn XSS)
  function renderHighlightedBarcode(linkEl, rawText, keywordLower) {
    if (!linkEl) return;
    linkEl.replaceChildren();

    if (!keywordLower) {
      linkEl.textContent = rawText;
      return;
    }

    const rawLower = rawText.toLowerCase();
    let cursor = 0;
    let idx = rawLower.indexOf(keywordLower, cursor);

    while (idx !== -1) {
      if (idx > cursor) {
        linkEl.appendChild(document.createTextNode(rawText.slice(cursor, idx)));
      }
      const mark = document.createElement("mark");
      mark.className = "bg-warning text-dark px-0 rounded-1";
      mark.textContent = rawText.slice(idx, idx + keywordLower.length);
      linkEl.appendChild(mark);

      cursor = idx + keywordLower.length;
      idx = rawLower.indexOf(keywordLower, cursor);
    }

    if (cursor < rawText.length) {
      linkEl.appendChild(document.createTextNode(rawText.slice(cursor)));
    }
  }

  function getSelectedIds() {
    return rows
      .filter((r) => !r.classList.contains("d-none"))
      .map((r) => r.querySelector(".chk-copy-item"))
      .filter((chk) => chk && chk.checked)
      .map((chk) => Number(chk.value));
  }

  function refreshBulkBar() {
    const visibleChks = rows
      .filter((r) => !r.classList.contains("d-none"))
      .map((r) => r.querySelector(".chk-copy-item"))
      .filter(Boolean);
    const checkedCount = visibleChks.filter((c) => c.checked).length;

    if (selectedCountEl) selectedCountEl.textContent = checkedCount;
    if (bulkBar) {
      bulkBar.classList.toggle("d-none", checkedCount === 0);
      bulkBar.classList.toggle("d-flex", checkedCount > 0);
    }
    if (selectAll) {
      selectAll.checked =
        visibleChks.length > 0 && checkedCount === visibleChks.length;
      selectAll.indeterminate =
        checkedCount > 0 && checkedCount < visibleChks.length;
    }
  }

  const tableContainer = document.getElementById("copyTableContainer");
  const noFilteredBox = document.getElementById("noFilteredCopiesBox");
  const btnResetFilters = document.getElementById("btnResetCopyFilters");

  function applyFilters() {
    const cond = filterCondition?.value || "";
    const st = filterStatus?.value || "";
    const loc = filterLocation?.value || "";
    const batch = filterBatch?.value || "";
    const kw = (filterBarcode?.value || "").trim().toLowerCase();
    let visible = 0;

    rows.forEach((row) => {
      const matchCond = !cond || row.dataset.condition === cond;
      const matchSt = !st || row.dataset.status === st;
      const matchLoc = !loc || row.dataset.location === loc;
      const matchBatch = !batch || row.dataset.batch === batch;
      const matchKw = !kw || (row.dataset.barcode || "").includes(kw);
      const show = matchCond && matchSt && matchLoc && matchBatch && matchKw;

      row.classList.toggle("d-none", !show);
      const barcodeLink = row.querySelector("[data-barcode-link]");
      const rawBarcode = row.dataset.barcodeRaw || "";
      renderHighlightedBarcode(barcodeLink, rawBarcode, show ? kw : "");

      if (!show) {
        const chk = row.querySelector(".chk-copy-item");
        if (chk) chk.checked = false;
      } else {
        visible++;
      }
    });

    if (copyCountInfo) {
      copyCountInfo.textContent = `Hiển thị ${visible} / ${rows.length} bản sao`;
    }

    // Hiện box thông báo ngay tại vùng bảng khi không có kết quả khớp
    const hasNoMatch = rows.length > 0 && visible === 0;
    if (tableContainer) tableContainer.classList.toggle("d-none", hasNoMatch);
    if (noFilteredBox) noFilteredBox.classList.toggle("d-none", !hasNoMatch);

    refreshBulkBar();
  }

  btnResetFilters?.addEventListener("click", () => {
    if (filterCondition) filterCondition.value = "";
    if (filterStatus) filterStatus.value = "";
    if (filterLocation) filterLocation.value = "";
    if (filterBarcode) filterBarcode.value = "";
    if (filterBatch) filterBatch.value = "";
    applyFilters();
    filterBarcode?.focus();
  });

  filterCondition?.addEventListener("change", applyFilters);
  filterStatus?.addEventListener("change", applyFilters);
  filterLocation?.addEventListener("change", applyFilters);
  filterBarcode?.addEventListener("input", applyFilters);
  filterBatch?.addEventListener("change", () => {
    btnEditSelectedBatch?.classList.toggle("d-none", !filterBatch.value);
    applyFilters();
  });

  if (config.initialBatchId && filterBatch) {
    const initialValue = String(config.initialBatchId);
    if (Array.from(filterBatch.options).some((option) => option.value === initialValue)) {
      filterBatch.value = initialValue;
      btnEditSelectedBatch?.classList.remove("d-none");
      applyFilters();

      requestAnimationFrame(() => {
        document.getElementById("copySection")?.scrollIntoView({ behavior: "smooth", block: "start" });
      });
    }
  }

  // Sắp xếp bảng bản sao khi bấm vào tiêu đề cột (Barcode, Đợt nhập, Vị trí, Trạng thái)
  const tableBody = document.getElementById("copyTableBody");
  const sortHeaders = Array.from(document.querySelectorAll("[data-sort-key]"));

  function sortCopyRows(key, dir) {
    if (!tableBody) return;
    const multiplier = dir === "asc" ? 1 : -1;

    rows.sort((a, b) => {
      if (key === "barcode") {
        return (a.dataset.barcode || "").localeCompare(b.dataset.barcode || "") * multiplier;
      }
      if (key === "date") {
        const da = a.dataset.date || "";
        const db = b.dataset.date || "";
        if (da === db) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        return da.localeCompare(db) * multiplier;
      }
      if (key === "location") {
        const la = a.dataset.locationName || "~";
        const lb = b.dataset.locationName || "~";
        if (la === lb) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        return la.localeCompare(lb, "vi") * multiplier;
      }
      if (key === "price") {
        const rawA = a.dataset.price;
        const rawB = b.dataset.price;
        const hasA = rawA !== undefined && rawA !== "";
        const hasB = rawB !== undefined && rawB !== "";
        if (!hasA && !hasB) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        if (!hasA) return 1;
        if (!hasB) return -1;
        const pa = Number(rawA);
        const pb = Number(rawB);
        if (pa === pb) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        return (pa - pb) * multiplier;
      }
      if (key === "condition") {
        const pa = Number(a.dataset.conditionPriority || 99);
        const pb = Number(b.dataset.conditionPriority || 99);
        if (pa === pb) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        return (pa - pb) * multiplier;
      }
      if (key === "status") {
        const pa = Number(a.dataset.statusPriority || 99);
        const pb = Number(b.dataset.statusPriority || 99);
        if (pa === pb) return (b.dataset.barcode || "").localeCompare(a.dataset.barcode || "");
        return (pa - pb) * multiplier;
      }
      return 0;
    });

    tableBody.append(...rows);
  }

  sortHeaders.forEach((th) => {
    th.addEventListener("click", () => {
      const key = th.dataset.sortKey;
      const currentDir = th.dataset.sortDir;
      let nextDir;
      if (!currentDir) {
        nextDir = key === "date" || key === "price" ? "desc" : "asc";
      } else {
        nextDir = currentDir === "asc" ? "desc" : "asc";
      }

      sortHeaders.forEach((other) => {
        other.dataset.sortDir = "";
        const icon = other.querySelector("[data-sort-icon]");
        if (icon) icon.className = "bi bi-arrow-down-up text-muted opacity-50 ms-1";
      });

      th.dataset.sortDir = nextDir;
      const activeIcon = th.querySelector("[data-sort-icon]");
      if (activeIcon) {
        activeIcon.className =
          nextDir === "asc"
            ? "bi bi-sort-up text-primary ms-1"
            : "bi bi-sort-down text-primary ms-1";
      }

      sortCopyRows(key, nextDir);
    });
  });

  selectAll?.addEventListener("change", () => {
    rows
      .filter((r) => !r.classList.contains("d-none"))
      .forEach((r) => {
        const chk = r.querySelector(".chk-copy-item");
        if (chk) chk.checked = selectAll.checked;
      });
    refreshBulkBar();
  });

  rows.forEach((r) => {
    r.querySelector(".chk-copy-item")?.addEventListener(
      "change",
      refreshBulkBar,
    );
  });

  btnClearSelection?.addEventListener("click", () => {
    rows.forEach((row) => {
      const checkbox = row.querySelector(".chk-copy-item");
      if (checkbox) checkbox.checked = false;
    });
    if (selectAll) {
      selectAll.checked = false;
      selectAll.indeterminate = false;
    }
    refreshBulkBar();
  });

  function showBulkMessage(text, isSuccess) {
    if (!msgBox) return;
    msgBox.textContent = text;
    msgBox.className = `alert alert-${isSuccess ? "success" : "danger"} m-3 mb-0`;
  }

  async function postBulk(url, payload) {
    const res = await fetch(url, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        RequestVerificationToken: token,
      },
      body: JSON.stringify(payload),
    });
    const data = await res.json();
    if (!res.ok) throw new Error(data.message || "Thao tác thất bại.");
    return data;
  }

  document.getElementById("btnBulkPrint")?.addEventListener("click", () => {
    const ids = getSelectedIds();
    if (ids.length === 0) return;
    window.open(
      `${config.printLabelsUrl}?bookId=${bookId}&ids=${ids.join(",")}`,
      "_blank",
    );
  });

  document
    .getElementById("btnConfirmBulkMove")
    ?.addEventListener("click", async () => {
      const ids = getSelectedIds();
      const locVal = document.getElementById("bulkLocationSelect")?.value;
      try {
        const data = await postBulk(config.bulkMoveUrl, {
          bookId,
          copyIds: ids,
          locationId: locVal ? Number(locVal) : null,
        });
        bootstrap.Modal.getInstance(
          document.getElementById("bulkMoveModal"),
        )?.hide();
        showBulkMessage(data.message, true);
        setTimeout(() => window.location.reload(), 500);
      } catch (err) {
        bootstrap.Modal.getInstance(
          document.getElementById("bulkMoveModal"),
        )?.hide();
        showBulkMessage(err.message, false);
      }
    });

  document
    .getElementById("btnConfirmBulkState")
    ?.addEventListener("click", async () => {
      const ids = getSelectedIds();
      const copyCondition =
        document.getElementById("bulkConditionSelect")?.value || null;
      const copyStatus =
        document.getElementById("bulkStatusSelect")?.value || null;
      try {
        const data = await postBulk(config.bulkStateUrl, {
          bookId,
          copyIds: ids,
          copyCondition,
          copyStatus,
        });
        bootstrap.Modal.getInstance(
          document.getElementById("bulkStateModal"),
        )?.hide();
        showBulkMessage(data.message, true);
        setTimeout(() => window.location.reload(), 500);
      } catch (err) {
        bootstrap.Modal.getInstance(
          document.getElementById("bulkStateModal"),
        )?.hide();
        showBulkMessage(err.message, false);
      }
    });

  document
    .getElementById("btnBulkDelete")
    ?.addEventListener("click", async () => {
      const ids = getSelectedIds();
      if (ids.length === 0) return;
      if (
        !confirm(
          `Bạn có muốn xóa ${ids.length} bản sao đã chọn?`,
        )
      )
        return;
      try {
        const data = await postBulk(config.bulkDeleteUrl, {
          bookId,
          copyIds: ids,
        });
        showBulkMessage(data.message, true);
        setTimeout(() => window.location.reload(), 500);
      } catch (err) {
        showBulkMessage(err.message, false);
      }
    });

  btnEditSelectedBatch?.addEventListener("click", () => {
    const selected = filterBatch?.selectedOptions?.[0];
    if (!selected || !filterBatch.value) return;

    document.getElementById("editBatchId").value = filterBatch.value;
    document.getElementById("editBatchCode").value = selected.dataset.code || "";
    window.setFlatpickrValue("#editBatchDate", selected.dataset.date || "", false);
    document.getElementById("editBatchSupplier").value = selected.dataset.supplier || "";
    document.getElementById("editBatchNotes").value = selected.dataset.notes || "";

    const priceDisplay = document.getElementById("editBatchPriceDisplay");
    const priceValue = document.getElementById("editBatchPriceValue");
    const digits = (selected.dataset.price || "").replace(/[^0-9]/g, "");
    priceValue.value = digits;
    priceDisplay.value = digits ? Number(digits).toLocaleString("vi-VN") : "";
    document.getElementById("editBatchError").className = "alert alert-danger d-none";

    bootstrap.Modal.getOrCreateInstance(document.getElementById("editBatchModal")).show();
  });

  document.querySelectorAll(".btn-edit-copy").forEach((button) => {
    button.addEventListener("shown.bs.modal", () => {});
    button.addEventListener("click", () => {
      document.getElementById("editCopyId").value = button.dataset.id || "";
      document.getElementById("editCopyBarcode").value = button.dataset.barcode || "";
      document.getElementById("editCopyLocation").value = button.dataset.location || "";
      document.getElementById("editCopyCondition").value = button.dataset.condition || "Good";

      const status = button.dataset.status || "Available";
      const statusSelect = document.getElementById("editCopyStatus");
      statusSelect.value = status;
      const locked = ["OnLoan", "Reserved", "Lost"].includes(status);
      statusSelect.disabled = locked;
      document.getElementById("editCopyStatusHelp").classList.toggle("d-none", !locked);
      document.getElementById("editCopyNotes").value = button.dataset.notes || "";
      document.getElementById("editCopyError").className = "alert alert-danger d-none";
    });
  });

  const editBatchPriceDisplay = document.getElementById("editBatchPriceDisplay");
  const editBatchPriceValue = document.getElementById("editBatchPriceValue");
  editBatchPriceDisplay?.addEventListener("input", () => {
    const digits = editBatchPriceDisplay.value.replace(/\D/g, "");
    editBatchPriceValue.value = digits;
    editBatchPriceDisplay.value = digits ? Number(digits).toLocaleString("vi-VN") : "";
  });

  document.getElementById("btnSaveCopy")?.addEventListener("click", async () => {
    const button = document.getElementById("btnSaveCopy");
    const errorBox = document.getElementById("editCopyError");
    const statusSelect = document.getElementById("editCopyStatus");

    button.disabled = true;
    errorBox.className = "alert alert-danger d-none";
    try {
      const response = await fetch(config.updateCopyUrl, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          RequestVerificationToken: token,
        },
        body: JSON.stringify({
          bookId,
          bookCopyId: Number(document.getElementById("editCopyId").value),
          locationId: document.getElementById("editCopyLocation").value
            ? Number(document.getElementById("editCopyLocation").value)
            : null,
          copyCondition: document.getElementById("editCopyCondition").value,
          copyStatus: statusSelect.value,
          notes: document.getElementById("editCopyNotes").value.trim() || null,
        }),
      });
      const result = await response.json();
      if (!response.ok) throw new Error(result.message || "Không thể cập nhật bản sao.");

      bootstrap.Modal.getInstance(document.getElementById("editCopyModal"))?.hide();
      showBulkMessage(result.message, true);
      setTimeout(() => window.location.reload(), 500);
    } catch (error) {
      errorBox.textContent = error.message;
      errorBox.className = "alert alert-danger";
    } finally {
      button.disabled = false;
    }
  });

  document.getElementById("btnSaveBatch")?.addEventListener("click", async () => {
    const button = document.getElementById("btnSaveBatch");
    const errorBox = document.getElementById("editBatchError");

    if (document.getElementById("editBatchDate").value
      && document.getElementById("editBatchDate").value > new Date().toISOString().slice(0, 10)) {
      errorBox.textContent = "Ngày nhập không được ở tương lai.";
      errorBox.className = "alert alert-danger";
      return;
    }

    button.disabled = true;
    errorBox.className = "alert alert-danger d-none";
    try {
      const response = await fetch(config.updateBatchUrl, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          RequestVerificationToken: token,
        },
        body: JSON.stringify({
          batchId: Number(document.getElementById("editBatchId").value),
          bookId,
          acquisitionDate: document.getElementById("editBatchDate").value,
          unitPrice: document.getElementById("editBatchPriceValue").value
            ? Number(document.getElementById("editBatchPriceValue").value)
            : null,
          supplierName: document.getElementById("editBatchSupplier").value.trim() || null,
          notes: document.getElementById("editBatchNotes").value.trim() || null,
        }),
      });
      const result = await response.json();
      if (!response.ok) throw new Error(result.message || "Không thể cập nhật đợt nhập.");

      bootstrap.Modal.getInstance(document.getElementById("editBatchModal"))?.hide();
      showBulkMessage(result.message, true);
      setTimeout(() => window.location.reload(), 500);
    } catch (error) {
      errorBox.textContent = error.message;
      errorBox.className = "alert alert-danger";
    } finally {
      button.disabled = false;
    }
  });
})();
