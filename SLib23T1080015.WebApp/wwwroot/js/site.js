(() => {
    // Nhanh chóng đưa focus tới trường lỗi đầu tiên trên các form quản trị.
    const invalid = document.querySelector('.input-validation-error, .validation-summary-errors:not(:empty)');
    if (invalid && invalid.matches('input, select, textarea')) invalid.focus();

    const copyConfig = window.bookCopyManagement;
    if (copyConfig) {
        const token = document.querySelector('#bookCopyToken input[name="__RequestVerificationToken"]')?.value;
        const message = document.getElementById('bookCopyMessage');
        document.querySelectorAll('[data-copy-save]').forEach(button => button.addEventListener('click', async () => {
            const row = button.closest('[data-book-copy-row]');
            button.disabled = true;
            try {
                const response = await fetch(copyConfig.updateUrl, {
                    method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                    body: JSON.stringify({ bookCopyId: Number(row.dataset.id), locationId: row.querySelector('[data-location]').value || null,
                        copyCondition: row.querySelector('[data-condition]').value, copyStatus: row.querySelector('[data-status]').value })
                });
                const result = await response.json();
                message.textContent = result.message || 'Không thể cập nhật bản sao.';
                message.className = `alert alert-${response.ok ? 'success' : 'danger'} mt-3`;
            } catch {
                message.textContent = 'Không thể kết nối để cập nhật bản sao.';
                message.className = 'alert alert-danger mt-3';
            } finally { button.disabled = false; }
        }));
    }

    const config = window.memberManagement;
    if (!config) return;
    const token = document.querySelector('#memberToken input[name="__RequestVerificationToken"]')?.value;
    const message = document.getElementById('memberMessage');
    const showMessage = (text, success) => {
        message.textContent = text;
        message.className = `alert alert-${success ? 'success' : 'danger'}`;
        message.scrollIntoView({ behavior: 'smooth', block: 'center' });
    };
    const post = async (url, data) => {
        const response = await fetch(url, {
            method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(data)
        });
        const result = await response.json();
        if (!response.ok) throw new Error(result.message || 'Không thể hoàn tất thao tác.');
        return result;
    };
    document.querySelectorAll('[data-member-status]').forEach(button => button.addEventListener('click', async () => {
        const status = button.dataset.memberStatus;
        const reason = status === 'Suspended' ? document.getElementById('suspendReason').value.trim() : null;
        if (status === 'Closed' && !confirm('Đóng thẻ độc giả này?')) return;
        button.disabled = true;
        try {
            const result = await post(config.changeUrl, { memberId: config.memberId, status, reason });
            showMessage(result.message, true);
            window.setTimeout(() => window.location.reload(), 650);
        } catch (error) { showMessage(error.message, false); button.disabled = false; }
    }));
    const months = document.getElementById('extendMonths');
    if (!months) return;
    const date = document.getElementById('extendDate');
    document.querySelectorAll('[name="extendMode"]').forEach(radio => radio.addEventListener('change', () => {
        const useDate = document.getElementById('modeDate').checked;
        date.disabled = !useDate; months.disabled = useDate;
    }));
    document.getElementById('extendSubmit').addEventListener('click', async event => {
        const button = event.currentTarget;
        button.disabled = true;
        try {
            const useDate = document.getElementById('modeDate').checked;
            const result = await post(config.extendUrl, { memberId: config.memberId, months: useDate ? null : Number(months.value), newExpiredAt: useDate ? date.value : null });
            showMessage(result.message, true);
            document.getElementById('expiryDisplay').textContent = result.displayDate;
            window.setTimeout(() => window.location.reload(), 650);
        } catch (error) { showMessage(error.message, false); button.disabled = false; }
    });
})();
