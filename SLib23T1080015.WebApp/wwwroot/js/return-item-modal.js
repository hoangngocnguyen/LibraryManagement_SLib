(() => {
    window.openReturnModal = (button) => {
        document.getElementById('returnLoanItemId').value = button.dataset.itemId;
        document.getElementById('returnBarcode').textContent = `Mã vạch: ${button.dataset.barcode}`;
        document.getElementById('returnBookTitle').textContent = button.dataset.title;
        document.getElementById('returnCondition').value = button.dataset.returnCondition || 'Good';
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
