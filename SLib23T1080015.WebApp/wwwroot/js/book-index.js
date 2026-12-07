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
