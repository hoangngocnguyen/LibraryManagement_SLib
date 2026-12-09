(() => {
    window.openReturnModal = (button) => {
        document.getElementById('returnLoanItemId').value = button.dataset.itemId;
        document.getElementById('returnBarcode').textContent = `Mã vạch: ${button.dataset.barcode}`;
        document.getElementById('returnBookTitle').textContent = button.dataset.title;
        const conditionSelect = document.getElementById('returnCondition');
        const borrowedCondition = button.dataset.copyCondition;
        const matchingOption = Array.from(conditionSelect.options)
            .find(option => option.value === borrowedCondition);
        if (matchingOption) {
            conditionSelect.value = matchingOption.value;
        }
        document.getElementById('returnNotes').value = '';
        bootstrap.Modal.getOrCreateInstance(document.getElementById('returnItemModal')).show();
    };

    window.openLostModal = (button) => {
        document.getElementById('lostLoanItemId').value = button.dataset.itemId;
        document.getElementById('lostBarcode').textContent = `Mã vạch: ${button.dataset.barcode}`;
        document.getElementById('lostBookTitle').textContent = button.dataset.title;
        document.getElementById('lostNotes').value = '';
        bootstrap.Modal.getOrCreateInstance(document.getElementById('reportLostModal')).show();
    };
})();
