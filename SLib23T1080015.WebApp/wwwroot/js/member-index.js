(() => {
    const table = document.getElementById('tblMember');
    const bulkBar = document.getElementById('memberBulkActionBar');
    const selectedCount = document.getElementById('selectedMemberCount');
    const selectAll = document.getElementById('chkSelectAllMembers');
    const clearButton = document.getElementById('btnClearMemberSelection');
    const printForm = document.getElementById('bulkPrintMembersForm');
    const hiddenIds = document.getElementById('bulkPrintMemberIds');

    if (!table || !bulkBar) return;

    const memberCheckboxes = () => Array.from(table.querySelectorAll('.chk-member-item'));

    function refreshSelection() {
        const checkboxes = memberCheckboxes();
        const checked = checkboxes.filter(checkbox => checkbox.checked);
        if (selectedCount) selectedCount.textContent = String(checked.length);

        bulkBar.classList.toggle('d-none', checked.length === 0);
        bulkBar.classList.toggle('d-flex', checked.length > 0);

        if (selectAll) {
            selectAll.checked = checkboxes.length > 0 && checked.length === checkboxes.length;
            selectAll.indeterminate = checked.length > 0 && checked.length < checkboxes.length;
        }
    }

    table.addEventListener('change', event => {
        if (event.target.id === 'chkSelectAllMembers') {
            memberCheckboxes().forEach(checkbox => { checkbox.checked = selectAll.checked; });
        }
        refreshSelection();
    });

    clearButton?.addEventListener('click', () => {
        memberCheckboxes().forEach(checkbox => { checkbox.checked = false; });
        refreshSelection();
    });

    printForm?.addEventListener('submit', event => {
        const ids = memberCheckboxes()
            .filter(checkbox => checkbox.checked)
            .map(checkbox => checkbox.value);

        if (ids.length === 0) {
            event.preventDefault();
            refreshSelection();
            return;
        }

        hiddenIds.replaceChildren();
        ids.forEach(id => {
            const input = document.createElement('input');
            input.type = 'hidden';
            input.name = 'memberIds';
            input.value = id;
            hiddenIds.appendChild(input);
        });
    });

    refreshSelection();
})();
