let memberEligible = false;
        let maxAllowed = 0;
        let loanPeriod = 14;
        let allowDuplicateBook = false;
        const selected = new Map();
        let memberSearchTimer;
        let bookLookupMap = new Map();
        let bookSearchTimer;
        let bookAlertTimer;
        const endpoints = document.getElementById('frmCreateLoan').dataset;
        const initialSelectedCopies = JSON.parse(document.getElementById('initialSelectedCopiesJson')?.textContent || '[]');

        const txtMember = document.getElementById('txtMemberKeyword');
        const btnClearMember = document.getElementById('btnClearMember');
        const memberDropdown = document.getElementById('memberDropdown');
        const memberInfoCard = document.getElementById('memberInfoCard');
        const memberWarning = document.getElementById('memberWarning');

        const txtBook = document.getElementById('txtBarcodeScan');
        const btnClearBook = document.getElementById('btnClearBookSearch');
        const bookDropdown = document.getElementById('bookDropdown');
        const bookScanAlert = document.getElementById('bookScanAlert');

        function showBookWarning(msg) {
            clearTimeout(bookAlertTimer);
            bookScanAlert.innerHTML = `<i class="bi bi-exclamation-triangle-fill me-1"></i>${msg}`;
            bookScanAlert.classList.remove('d-none');
            bookAlertTimer = setTimeout(() => bookScanAlert.classList.add('d-none'), 4000);
        }

        function refreshSubmit() {
            const count = selected.size;
            document.getElementById('btnSubmitLoan').disabled = !memberEligible || count === 0 || count > maxAllowed;
            document.getElementById('bookCount').innerHTML = `Tổng: ${count} cuốn`;
            document.getElementById('remainingLimit').innerHTML = memberEligible
                ? `<i class="bi bi-info-circle me-1"></i>Hạn mức còn lại sau khi mượn: <strong>${Math.max(0, maxAllowed - count)}</strong> cuốn`
                : '<i class="bi bi-info-circle me-1"></i>Chọn độc giả để xem hạn mức';
        }

        // ================= 1. XỬ LÝ BẠN ĐỌC (INLINE) =================
        function resetMemberState() {
            memberEligible = false;
            maxAllowed = 0;
            allowDuplicateBook = false;
            document.getElementById('hdnMemberId').value = 0;
            txtMember.value = '';
            btnClearMember.classList.add('d-none');
            memberDropdown.classList.add('d-none');
            memberWarning.classList.add('d-none');

            memberInfoCard.className = 'border rounded-3 p-4 bg-light bg-opacity-75 text-center text-muted my-auto';
            memberInfoCard.innerHTML = `
                <i class="bi bi-person-bounding-box fs-1 text-secondary opacity-50 d-block mb-2"></i>
                <div class="fw-medium text-body mb-1">Chưa chọn bạn đọc</div>
                <div class="small">Quét mã thẻ, gõ SĐT hoặc họ tên vào ô phía trên — nếu khớp 1 độc giả hệ thống sẽ tự động chọn ngay.</div>
            `;
            refreshSubmit();
            txtMember.focus();
        }

        async function loadMember(id, autoFocusBook = true) {
            memberDropdown.classList.add('d-none');
            const r = await fetch(`${endpoints.checkMemberUrl}/${id}`);
            const m = await r.json();

            if (!m.memberCode) {
                memberEligible = false;
                maxAllowed = 0;
                document.getElementById('hdnMemberId').value = 0;
                memberInfoCard.className = 'border rounded-3 p-3 bg-light text-center text-danger my-auto';
                memberInfoCard.textContent = m.error || 'Không tìm thấy bạn đọc được chọn.';
                memberWarning.textContent = m.error || 'Không tìm thấy bạn đọc được chọn.';
                memberWarning.classList.remove('d-none');
                refreshSubmit();
                return;
            }

            memberEligible = !!m.eligible;
            maxAllowed = m.maxAllowed || 0;
            loanPeriod = m.loanPeriodDays || 14;
            allowDuplicateBook = !!m.allowDuplicateBook;

            document.getElementById('hdnMemberId').value = id;
            txtMember.value = `${m.memberCode} - ${m.fullName}`;
            btnClearMember.classList.remove('d-none');

            const dueDate = new Date();
            dueDate.setDate(dueDate.getDate() + loanPeriod);

            memberInfoCard.className = `border rounded-3 p-3 bg-white text-start shadow-xs ${memberEligible ? 'border-primary-subtle' : 'border-danger-subtle'}`;
            memberInfoCard.innerHTML = `
                <div class="d-flex justify-content-between align-items-start gap-2 pb-2 mb-2 border-bottom">
                    <div>
                        <span class="badge bg-primary-subtle text-primary border border-primary-subtle font-monospace mb-1">${m.memberCode}</span>
                        <h6 class="fw-bold text-body mb-0">${m.fullName}</h6>
                    </div>
                    <span class="badge ${memberEligible ? 'bg-success-subtle text-success-emphasis border border-success-subtle' : 'bg-danger-subtle text-danger-emphasis border border-danger-subtle'}">
                        ${memberEligible ? 'Đủ điều kiện mượn' : 'Không đủ điều kiện'}
                    </span>
                </div>
                <div class="row g-2 small">
                    <div class="col-6">
                        <span class="text-muted d-block">Hạng thẻ</span>
                        <span class="fw-medium">${m.memberTypeName || '—'}</span>
                    </div>
                    <div class="col-12">
                        <span class="text-muted">Mượn trùng đầu sách</span>
                        <span class="fw-medium">${allowDuplicateBook ? 'Được phép' : 'Không được phép'}</span>
                    </div>
                    <div class="col-6">
                        <span class="text-muted d-block">Hạn thẻ</span>
                        <span class="fw-medium">${m.expiredAt ? new Date(m.expiredAt).toLocaleDateString('vi-VN') : 'Vô thời hạn'}</span>
                    </div>
                    <div class="col-6">
                        <span class="text-muted d-block">Đang mượn / Tối đa</span>
                        <span class="fw-medium">${m.activeCount || 0} / ${m.maxActiveLoans || 0} cuốn</span>
                    </div>
                    <div class="col-6">
                        <span class="text-muted d-block">Được mượn thêm</span>
                        <span class="fw-bold text-primary">${m.maxAllowed || 0} cuốn</span>
                    </div>
                    <div class="col-12 pt-1 mt-1 border-top text-muted">
                        <i class="bi bi-calendar-event me-1"></i>Thời hạn mượn: <strong>${loanPeriod} ngày</strong> (Dự kiến trả: <strong>${dueDate.toLocaleDateString('vi-VN')}</strong>)
                    </div>
                </div>
            `;

            memberWarning.classList.toggle('d-none', !!m.eligible);
            if (!m.eligible) {
                memberWarning.innerHTML = `<i class="bi bi-exclamation-triangle-fill me-1"></i>${m.error || 'Bạn đọc không đủ điều kiện mượn.'}`;
            }

            refreshSubmit();

            if (autoFocusBook && memberEligible) {
                txtBook.focus();
            }
        }

        async function searchMembersInline(autoSelectSingle = false) {
            const k = txtMember.value.trim();
            if (!k) {
                memberDropdown.classList.add('d-none');
                return;
            }

            btnClearMember.classList.remove('d-none');

            try {
                const r = await fetch(`${endpoints.searchMembersUrl}?keyword=${encodeURIComponent(k)}`);
                if (!r.ok) throw new Error('Không thể tra cứu bạn đọc');

                const rows = await r.json();

                if (autoSelectSingle && rows.length === 1) {
                    await loadMember(rows[0].memberId, true);
                    return;
                }

                if (!rows.length) {
                    memberDropdown.innerHTML = `
                        <div class="list-group-item text-muted small py-2">
                            <i class="bi bi-search me-1"></i>Không tìm thấy bạn đọc khớp với "<strong>${k}</strong>"
                        </div>`;
                    memberDropdown.classList.remove('d-none');
                    return;
                }

                memberDropdown.innerHTML = rows.map(m => `
                    <button type="button" class="list-group-item list-group-item-action py-2 px-3" onclick="loadMember(${m.memberId}, true)">
                        <div class="d-flex justify-content-between align-items-center">
                            <div>
                                <span class="badge bg-light text-dark border font-monospace me-1">${m.memberCode}</span>
                                <strong>${m.fullName}</strong>
                            </div>
                            <span class="text-muted small">${m.phone || m.email || ''}</span>
                        </div>
                    </button>
                `).join('');
                memberDropdown.classList.remove('d-none');
            } catch (ex) {
                memberDropdown.innerHTML = `<div class="list-group-item text-danger small">${ex.message}</div>`;
                memberDropdown.classList.remove('d-none');
            }
        }

        document.getElementById('btnSearchMember').addEventListener('click', () => searchMembersInline(true));
        btnClearMember.addEventListener('click', resetMemberState);

        txtMember.addEventListener('keydown', e => {
            if (e.key === 'Enter') {
                e.preventDefault();
                clearTimeout(memberSearchTimer);
                searchMembersInline(true);
            } else if (e.key === 'Escape') {
                memberDropdown.classList.add('d-none');
            }
        });

        txtMember.addEventListener('input', () => {
            clearTimeout(memberSearchTimer);
            const k = txtMember.value.trim();
            btnClearMember.classList.toggle('d-none', !k && Number(document.getElementById('hdnMemberId').value) === 0);
            if (!k) {
                memberDropdown.classList.add('d-none');
                return;
            }
            memberSearchTimer = setTimeout(() => searchMembersInline(false), 300);
        });

        // ================= 2. XỬ LÝ SÁCH MƯỢN (INLINE) =================
        function hasSelectedBookTitle(bookId) {
            return !allowDuplicateBook && Array.from(selected.values()).some(c => c.bookId === bookId);
        }

        function validateAndAddCopy(copy) {
            if (!memberEligible) {
                showBookWarning('Vui lòng chọn bạn đọc đủ điều kiện mượn trước.');
                txtMember.focus();
                return false;
            }
            if (selected.size >= maxAllowed) {
                showBookWarning(`Đã đạt giới hạn tối đa (${maxAllowed} cuốn) của bạn đọc này.`);
                bookDropdown.classList.add('d-none');
                return false;
            }
            if (selected.has(copy.bookCopyId)) {
                showBookWarning(`Bản sao <strong>${copy.barcode}</strong> đã có trong danh sách.`);
                return false;
            }
            if (hasSelectedBookTitle(copy.bookId)) {
                showBookWarning(`Đầu sách "<strong>${copy.title}</strong>" đã được chọn (không mượn trùng 2 bản cùng đầu sách).`);
                return false;
            }

            bookScanAlert.classList.add('d-none');
            selected.set(copy.bookCopyId, copy);
            renderBooks();
            return true;
        }

        async function handleBookEnter(keyword) {
            if (!keyword) return;
            clearTimeout(bookSearchTimer);

            // Thử kiểm tra khớp mã vạch trực tiếp trước (nhanh nhất cho máy quét barcode)
            const r = await fetch(`${endpoints.checkBarcodeUrl}/${encodeURIComponent(keyword)}`);
            const d = await r.json();

            if (d.valid && d.copy) {
                if (validateAndAddCopy(d.copy)) {
                    txtBook.value = '';
                    btnClearBook.classList.add('d-none');
                    bookDropdown.classList.add('d-none');
                }
                return;
            }

            // Nếu không phải mã vạch hợp lệ -> tìm theo tên sách / tác giả / ISBN ngay tại dropdown
            await searchBooksInline(true);
        }

        async function searchBooksInline(autoPickSingle = false) {
            const k = txtBook.value.trim();
            if (!k) {
                bookDropdown.classList.add('d-none');
                btnClearBook.classList.add('d-none');
                return;
            }

            btnClearBook.classList.remove('d-none');

            try {
                const r = await fetch(`${endpoints.searchAvailableBooksUrl}?keyword=${encodeURIComponent(k)}`);
                if (!r.ok) throw new Error('Không thể tra cứu sách');

                const rows = await r.json();
                bookLookupMap = new Map(rows.map(c => [c.bookCopyId, c]));

                // Nếu nhấn Enter / bấm Tìm và chỉ có đúng 1 bản sao khớp -> thêm thẳng luôn
                if (autoPickSingle && rows.length === 1) {
                    if (validateAndAddCopy(rows[0])) {
                        txtBook.value = '';
                        btnClearBook.classList.add('d-none');
                        bookDropdown.classList.add('d-none');
                    }
                    return;
                }

                if (!rows.length) {
                    bookDropdown.innerHTML = `
                        <div class="list-group-item text-muted small py-2">
                            <i class="bi bi-search me-1"></i>Không tìm thấy bản sao khả dụng khớp với "<strong>${k}</strong>"
                        </div>`;
                    bookDropdown.classList.remove('d-none');
                    return;
                }

                bookDropdown.innerHTML = rows.map(c => {
                    const alreadyPicked = selected.has(c.bookCopyId) || hasSelectedBookTitle(c.bookId);
                    return `
                        <div class="list-group-item list-group-item-action d-flex justify-content-between align-items-center gap-2 py-2 px-3 ${alreadyPicked ? 'bg-light opacity-75' : ''}">
                            <div class="d-flex align-items-center gap-2 overflow-hidden">
                                <img src="${c.coverImagePath || '/images/no-cover.png'}" class="rounded border flex-shrink-0"
                                     style="width:32px;height:42px;object-fit:cover" onerror="this.style.display='none'" />
                                <div class="text-truncate">
                                    <div class="fw-semibold text-truncate">${c.title}</div>
                                    <div class="small text-muted text-truncate">
                                        <span class="badge bg-light text-dark border font-monospace me-1">${c.barcode}</span>
                                        ${c.authorsSummary || ''} · ${c.locationName || 'Chưa xếp kệ'}
                                    </div>
                                </div>
                            </div>
                            <button type="button"
                                    class="btn btn-sm ${alreadyPicked ? 'btn-secondary disabled' : 'btn-outline-primary'} flex-shrink-0"
                                    onclick="pickBookInline(${c.bookCopyId})" ${alreadyPicked ? 'disabled' : ''}>
                                ${alreadyPicked ? 'Đã chọn' : '<i class="bi bi-plus-lg me-1"></i>Thêm'}
                            </button>
                        </div>
                    `;
                }).join('');
                bookDropdown.classList.remove('d-none');
            } catch (ex) {
                bookDropdown.innerHTML = `<div class="list-group-item text-danger small">${ex.message}</div>`;
                bookDropdown.classList.remove('d-none');
            }
        }

        window.pickBookInline = function (id) {
            const c = bookLookupMap.get(id);
            if (!c) return;

            if (validateAndAddCopy(c)) {
                txtBook.value = '';
                btnClearBook.classList.add('d-none');
                bookDropdown.classList.add('d-none');
                txtBook.focus();
            }
        };

        document.getElementById('btnSearchBookInline').addEventListener('click', () => searchBooksInline(true));
        btnClearBook.addEventListener('click', () => {
            txtBook.value = '';
            btnClearBook.classList.add('d-none');
            bookDropdown.classList.add('d-none');
            txtBook.focus();
        });

        txtBook.addEventListener('keydown', e => {
            if (e.key === 'Enter') {
                e.preventDefault();
                handleBookEnter(e.target.value.trim());
            } else if (e.key === 'Escape') {
                bookDropdown.classList.add('d-none');
            }
        });

        txtBook.addEventListener('input', () => {
            clearTimeout(bookSearchTimer);
            const k = txtBook.value.trim();
            btnClearBook.classList.toggle('d-none', !k);
            if (!k) {
                bookDropdown.classList.add('d-none');
                return;
            }
            bookSearchTimer = setTimeout(() => searchBooksInline(false), 300);
        });

        // Ẩn dropdown khi click ra ngoài vùng tìm kiếm tương ứng
        document.addEventListener('click', e => {
            if (!document.getElementById('memberSearchWrapper').contains(e.target)) {
                memberDropdown.classList.add('d-none');
            }
            if (!document.getElementById('bookSearchWrapper').contains(e.target)) {
                bookDropdown.classList.add('d-none');
            }
        });

        function renderBooks() {
            const tb = document.querySelector('#tblSelectedBooks tbody');
            tb.innerHTML = '';

            if (!selected.size) {
                tb.innerHTML = `
                    <tr id="emptyBookRow">
                        <td colspan="5" class="text-center text-muted py-5">
                            <i class="bi bi-upc fs-2 d-block mb-1 opacity-50"></i>
                            <span>Chưa có cuốn sách nào được chọn</span>
                        </td>
                    </tr>`;
            }

            selected.forEach((c, id) => {
                tb.insertAdjacentHTML('beforeend', `
                    <tr data-id="${id}">
                        <td class="text-center">
                            <img src="${c.coverImagePath || '/images/no-cover.png'}" class="rounded border" style="width:36px;height:46px;object-fit:cover" onerror="this.style.display='none'" />
                        </td>
                        <td><span class="badge bg-secondary-subtle text-secondary-emphasis border font-monospace">${c.barcode}</span></td>
                        <td>
                            <div class="fw-semibold">${c.title}</div>
                            <div class="small text-muted">${c.authorsSummary || ''}</div>
                        </td>
                        <td class="small text-muted">${c.locationName || '—'}</td>
                        <td class="text-center">
                            <button type="button" class="btn btn-sm btn-outline-danger border-0" onclick="removeBook(${id})" title="Bỏ chọn">
                                <i class="bi bi-trash"></i>
                            </button>
                            <input type="hidden" name="BookCopyIds" value="${id}" />
                        </td>
                    </tr>
                `);
            });

            refreshSubmit();
        }

        window.removeBook = function (id) {
            selected.delete(id);
            renderBooks();
        };

        async function restoreSubmittedForm() {
            initialSelectedCopies.forEach(copy => selected.set(copy.bookCopyId, copy));
            renderBooks();

            const memberId = Number(document.getElementById('hdnMemberId').value);
            if (memberId > 0) {
                await loadMember(memberId, false);
            }
        }

        restoreSubmittedForm();
