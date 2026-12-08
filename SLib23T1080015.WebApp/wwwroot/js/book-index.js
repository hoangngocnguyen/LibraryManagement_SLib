(() => {
    const listContainer = document.getElementById('bookListContainer');
    const bulkBar = document.getElementById('bookBulkActionBar');
    const selectedCountEl = document.getElementById('selectedBookCount');
    const btnClear = document.getElementById('btnClearBookSelection');
    const btnBulkDelete = document.getElementById('btnBulkDeleteBooks');

    const modalEl = document.getElementById('deletePermanentModal');
    const modalMessage = document.getElementById('deletePermanentMessage');
    const hiddenInputsContainer = document.getElementById('deletePermanentHiddenInputs');

    if (!listContainer || !bulkBar || !modalEl) return;

    function getEnabledCheckboxes() {
        return Array.from(listContainer.querySelectorAll('.chk-book-item:not(:disabled)'));
    }

    function getSelectedItems() {
        return getEnabledCheckboxes()
            .filter(chk => chk.checked)
            .map(chk => ({ id: Number(chk.value), title: chk.dataset.bookTitle || `#${chk.value}` }));
    }

    function refreshBulkBar() {
        const enabled = getEnabledCheckboxes();
        const checkedCount = enabled.filter(c => c.checked).length;

        if (selectedCountEl) selectedCountEl.textContent = checkedCount;
        bulkBar.classList.toggle('d-none', checkedCount === 0);
        bulkBar.classList.toggle('d-flex', checkedCount > 0);

        const selectAll = listContainer.querySelector('#chkSelectAllBooks');
        if (selectAll) {
            selectAll.checked = enabled.length > 0 && checkedCount === enabled.length;
            selectAll.indeterminate = checkedCount > 0 && checkedCount < enabled.length;
        }
    }

    function openDeleteModal(items) {
        if (!items || items.length === 0 || !hiddenInputsContainer || !modalMessage) return;

        hiddenInputsContainer.replaceChildren();
        items.forEach(item => {
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = 'bookIds';
            input.value = String(item.id);
            hiddenInputsContainer.appendChild(input);
        });

        modalMessage.replaceChildren();
        if (items.length === 1) {
            modalMessage.appendChild(document.createTextNode('Bạn sắp xóa vĩnh viễn đầu sách '));
            const strong = document.createElement('strong');
            strong.textContent = items[0].title;
            modalMessage.appendChild(strong);
            modalMessage.appendChild(document.createTextNode(' cùng toàn bộ bản sao, ảnh bìa và thông tin liên quan.'));
        } else {
            modalMessage.appendChild(document.createTextNode('Bạn sắp xóa vĩnh viễn '));
            const strong = document.createElement('strong');
            strong.textContent = `${items.length} đầu sách`;
            modalMessage.appendChild(strong);
            modalMessage.appendChild(document.createTextNode(' đã chọn cùng toàn bộ bản sao và ảnh bìa liên quan.'));
        }

        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    }

    // Event delegation trên #bookListContainer để giữ hoạt động sau mỗi lần AJAX load bảng
    listContainer.addEventListener('change', (e) => {
        if (e.target.id === 'chkSelectAllBooks') {
            const checked = e.target.checked;
            getEnabledCheckboxes().forEach(chk => { chk.checked = checked; });
            refreshBulkBar();
        } else if (e.target.classList.contains('chk-book-item')) {
            refreshBulkBar();
        }
    });

    listContainer.addEventListener('click', (e) => {
        const singleBtn = e.target.closest('[data-delete-permanent-single]');
        if (!singleBtn) return;

        const id = Number(singleBtn.dataset.bookId);
        const title = singleBtn.dataset.bookTitle || `#${id}`;
        if (id > 0) openDeleteModal([{ id, title }]);
    });

    btnClear?.addEventListener('click', () => {
        getEnabledCheckboxes().forEach(chk => { chk.checked = false; });
        refreshBulkBar();
    });

    btnBulkDelete?.addEventListener('click', () => {
        const items = getSelectedItems();
        if (items.length > 0) openDeleteModal(items);
    });

    window.BookIndexDelete = { refresh: refreshBulkBar };
    refreshBulkBar();
})();

const filterForm = document.getElementById('bookFilterForm');
        const listContainer = document.getElementById('bookListContainer');
        const searchInput = document.getElementById('txtSearchKeyword');
        const searchSpinner = document.getElementById('searchSpinner');
        let searchAbortController = null;
        let debounceTimer = null;

        async function fetchBookList() {
            if (!filterForm || !listContainer) return;

            if (searchAbortController) {
                searchAbortController.abort();
            }
            searchAbortController = new AbortController();

            const formData = new FormData(filterForm);
            const params = new URLSearchParams();
            for (const [k, v] of formData.entries()) {
                if (v !== '') params.append(k, v);
            }

            const baseUrl = filterForm.getAttribute('action') || window.location.pathname;
            const queryStr = params.toString();
            const targetUrl = queryStr ? `${baseUrl}?${queryStr}` : baseUrl;

            searchSpinner?.classList.remove('d-none');
            listContainer.classList.add('opacity-50');

            try {
                const response = await fetch(targetUrl, {
                    method: 'GET',
                    headers: { 'X-Requested-With': 'XMLHttpRequest' },
                    signal: searchAbortController.signal
                });
                if (!response.ok) throw new Error('Lỗi tải dữ liệu');

                const html = await response.text();
                listContainer.innerHTML = html;
                highlightSearchResults(searchInput?.value || '');
                window.BookIndexDelete?.refresh();
                window.history.replaceState({}, '', targetUrl);
            } catch (err) {
                if (err.name === 'AbortError') return;
                filterForm.submit();
            } finally {
                searchSpinner?.classList.add('d-none');
                listContainer.classList.remove('opacity-50');
            }
        }

        function highlightTextNode(el, rawText, keyword) {
            el.replaceChildren();
            if (!keyword) {
                el.textContent = rawText;
                return;
            }

            const rawLower = rawText.toLowerCase();
            const kwLower = keyword.toLowerCase();
            let cursor = 0;
            let idx = rawLower.indexOf(kwLower, cursor);

            // Fallback tìm không dấu tiếng Việt nếu tìm chính xác không khớp
            if (idx === -1 && window.SLibSelect?.normalizeVietnamese) {
                const normQuery = window.SLibSelect.normalizeVietnamese(keyword);
                if (normQuery) {
                    let normText = '';
                    const indexMap = [];
                    for (let i = 0; i < rawText.length; i++) {
                        const normChar = window.SLibSelect.normalizeVietnamese(rawText[i]);
                        for (let j = 0; j < normChar.length; j++) {
                            normText += normChar[j];
                            indexMap.push(i);
                        }
                    }
                    let nIdx = normText.indexOf(normQuery);
                    while (nIdx !== -1) {
                        const origStart = indexMap[nIdx];
                        const origEnd = indexMap[nIdx + normQuery.length - 1] + 1;
                        if (origStart > cursor) {
                            el.appendChild(document.createTextNode(rawText.slice(cursor, origStart)));
                        }
                        const mark = document.createElement('mark');
                        mark.className = 'bg-warning text-dark px-0 rounded-1';
                        mark.textContent = rawText.slice(origStart, origEnd);
                        el.appendChild(mark);
                        cursor = origEnd;
                        nIdx = normText.indexOf(normQuery, nIdx + normQuery.length);
                    }
                    if (cursor < rawText.length) {
                        el.appendChild(document.createTextNode(rawText.slice(cursor)));
                    }
                    return;
                }
            }

            while (idx !== -1) {
                if (idx > cursor) {
                    el.appendChild(document.createTextNode(rawText.slice(cursor, idx)));
                }
                const mark = document.createElement('mark');
                mark.className = 'bg-warning text-dark px-0 rounded-1';
                mark.textContent = rawText.slice(idx, idx + kwLower.length);
                el.appendChild(mark);

                cursor = idx + kwLower.length;
                idx = rawLower.indexOf(kwLower, cursor);
            }

            if (cursor < rawText.length) {
                el.appendChild(document.createTextNode(rawText.slice(cursor)));
            }
        }

        function highlightSearchResults(rawKeyword) {
            const keyword = (rawKeyword || '').trim();
            if (!keyword) return;
            listContainer?.querySelectorAll('[data-highlight-target]').forEach(el => {
                const text = (el.textContent || '').trim();
                if (text) highlightTextNode(el, text, keyword);
            });
        }

        // Highlight ngay khi trang vừa load nếu đã có SearchKeyword trên URL
        document.addEventListener('DOMContentLoaded', () => {
            highlightSearchResults(searchInput?.value || '');
        });

        // Tìm kiếm tức thời khi gõ (debounce 280ms)
        searchInput?.addEventListener('input', () => {
            const pageInput = filterForm?.querySelector('input[name="PageIndex"]');
            if (pageInput) pageInput.value = '1';

            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(() => {
                fetchBookList();
            }, 280);
        });

        function removeFilter(elementId, valueToRemove) {
            const el = document.getElementById(elementId);
            if (el) {
                if (el.type === 'checkbox') {
                    el.checked = false;
                } else if (el.tomselect && valueToRemove !== undefined) {
                    el.tomselect.removeItem(String(valueToRemove), true);
                } else if (el.multiple && valueToRemove !== undefined) {
                    Array.from(el.options).forEach(opt => {
                        if (opt.value === String(valueToRemove)) opt.selected = false;
                    });
                } else {
                    el.value = '';
                }
            }
            const pageInput = filterForm?.querySelector('input[name="PageIndex"]');
            if (pageInput) pageInput.value = '1';
            filterForm.submit();
        }

        function resetModalFilters() {
            const selectIds = ['selCategoryIds', 'selAuthorIds', 'selPublisherIds', 'selLanguageIds'];
            selectIds.forEach(id => {
                const el = document.getElementById(id);
                if (!el) return;
                if (el.tomselect) el.tomselect.clear(true);
                else Array.from(el.options).forEach(opt => { opt.selected = false; });
            });

            const selStockStatus = document.getElementById('selStockStatus');
            if (selStockStatus) selStockStatus.value = '';

            const chkIncludeInactive = document.getElementById('chkIncludeInactive');
            if (chkIncludeInactive) chkIncludeInactive.checked = false;
        }

        function goToPage(page) {
            const pageInput = filterForm?.querySelector('input[name="PageIndex"]');
            if (!filterForm || !pageInput) return;
            pageInput.value = page;
            fetchBookList();
        }

        function changePageSize(size) {
            const sizeInput = filterForm?.querySelector('input[name="PageSize"]');
            const pageInput = filterForm?.querySelector('input[name="PageIndex"]');
            if (!filterForm || !sizeInput || !pageInput) return;
            sizeInput.value = size;
            pageInput.value = '1';
            fetchBookList();
        }
