(() => {
    const successMessageKey = 'returnWorkflowSuccessMessage';
    let successMessage = null;
    try {
        successMessage = sessionStorage.getItem(successMessageKey);
        if (successMessage) sessionStorage.removeItem(successMessageKey);
    } catch { }
    if (successMessage) {
        const pageContent = document.querySelector('.app-content .container-fluid');
        if (pageContent) {
            const alert = document.createElement('div');
            alert.className = 'alert alert-success alert-dismissible fade show';
            alert.setAttribute('role', 'alert');
            alert.innerHTML = '<i class="bi bi-check-circle-fill me-2"></i>';
            alert.append(document.createTextNode(successMessage));
            const closeButton = document.createElement('button');
            closeButton.type = 'button';
            closeButton.className = 'btn-close';
            closeButton.dataset.bsDismiss = 'alert';
            closeButton.setAttribute('aria-label', 'Đóng');
            alert.append(closeButton);
            pageContent.insertBefore(alert, pageContent.firstChild);
        }
    }

    const modalElement = document.getElementById('returnWorkflowModal');
    if (!modalElement) return;

    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    const actionTabs = Array.from(document.querySelectorAll('#workflowActions [data-action]'));
    const renewTab = document.getElementById('workflowRenewTab');
    const renewTabWrapper = document.getElementById('workflowRenewTabWrapper');
    const renewDisabledReason = document.getElementById('workflowRenewDisabledReason');
    const confirmButton = document.getElementById('workflowConfirm');
    const messageBox = document.getElementById('workflowMessage');
    let currentItem = null;

    const conditionLabels = { New: 'Mới', Good: 'Tốt', Fair: 'Trung bình', Damaged: 'Hư hỏng' };
    const conditionRanks = { New: 0, Good: 1, Fair: 2, Damaged: 3 };
    const formatDate = value => {
        if (!value) return '—';
        return /^\d{4}-\d{2}-\d{2}/.test(value)
            ? value.slice(0, 10).split('-').reverse().join('/')
            : value;
    };

    function showAction(action) {
        messageBox.classList.add('d-none');
        actionTabs.forEach(tab => {
            const selected = tab.dataset.action === action;
            tab.classList.toggle('active', selected);
            tab.setAttribute('aria-selected', selected ? 'true' : 'false');
            if (tab.dataset.action === 'lost') {
                tab.classList.toggle('bg-danger-subtle', selected);
                tab.classList.toggle('border', selected);
                tab.classList.toggle('border-danger-subtle', selected);
            }
            if (tab.dataset.action === 'renew') {
                tab.classList.toggle('bg-success-subtle', selected);
                tab.classList.toggle('border', selected);
                tab.classList.toggle('border-success-subtle', selected);
            }
        });
        document.getElementById('workflowReturnFields').classList.toggle('d-none', action !== 'return');
        document.getElementById('workflowLostFields').classList.toggle('d-none', action !== 'lost');
        document.getElementById('workflowRenewFields').classList.toggle('d-none', action !== 'renew');

        const canRenew = Boolean(currentItem?.canRenew);
        const disabledReason = currentItem?.renewalDisabledReason || 'Điều kiện gia hạn chưa được xác định.';
        renewTab.disabled = !canRenew;
        renewTab.title = canRenew ? '' : `Không thể gia hạn: ${disabledReason}`;
        renewTabWrapper.title = renewTab.title;
        renewTabWrapper.tabIndex = canRenew ? -1 : 0;
        renewDisabledReason.textContent = canRenew ? '' : `Không thể gia hạn: ${disabledReason}`;
        renewDisabledReason.classList.toggle('d-none', canRenew);
        confirmButton.disabled = action === 'renew' && !canRenew;
        confirmButton.className = `btn ${action === 'lost' ? 'btn-danger' : action === 'renew' ? 'btn-success' : 'btn-primary'}`;
        confirmButton.innerHTML = action === 'lost'
            ? '<i class="bi bi-exclamation-triangle me-1"></i>Xác nhận báo mất'
            : action === 'renew'
                ? '<i class="bi bi-calendar-plus me-1"></i>Xác nhận gia hạn'
                : '<i class="bi bi-check2 me-1"></i>Xác nhận trả sách';

        document.getElementById('workflowRenewMessage').textContent =
            `Gia hạn thêm ${currentItem?.renewalDays || 0} ngày. Hạn mới sẽ được tính từ hạn trả hiện tại.`;
    }

    window.openReturnWorkflow = (item, startAction = 'return') => {
        currentItem = {
            loanItemId: item.loanItemId,
            barcode: item.barcode,
            bookTitle: item.bookTitle,
            loanCode: item.loanCode,
            memberCode: item.memberCode,
            memberName: item.memberName,
            borrowedAt: item.borrowedAt,
            dueAt: item.dueAt,
            isOverdue: item.isOverdue,
            borrowCondition: item.borrowCondition || item.copyCondition,
            renewalCount: Number(item.renewalCount || 0),
            maxRenewals: Number(item.maxRenewals || 0),
            renewalDays: Number(item.renewalDays || 0),
            canRenew: Boolean(item.canRenew),
            renewalDisabledReason: item.renewalDisabledReason
        };

        document.getElementById('workflowLoanItemId').value = currentItem.loanItemId;
        document.getElementById('workflowBookTitle').textContent = currentItem.bookTitle || '';
        document.getElementById('workflowBarcode').textContent = `Mã vạch: ${currentItem.barcode || ''}`;
        document.getElementById('workflowLoanCode').textContent = currentItem.loanCode || '—';
        document.getElementById('workflowMember').textContent = currentItem.memberName
            ? `${currentItem.memberCode || ''} ${currentItem.memberName}`.trim()
            : '—';
        document.getElementById('workflowBorrowedAt').textContent = formatDate(currentItem.borrowedAt);
        document.getElementById('workflowDueAt').textContent = formatDate(currentItem.dueAt);
        document.getElementById('workflowBorrowCondition').textContent = conditionLabels[currentItem.borrowCondition] || 'Chưa lưu';
        document.getElementById('workflowRenewals').textContent = `${currentItem.renewalCount}/${currentItem.maxRenewals}`;

        const conditionInputs = Array.from(document.querySelectorAll('input[name="workflowCondition"]'));
        const borrowedRank = conditionRanks[currentItem.borrowCondition];
        conditionInputs.forEach(option => {
            option.disabled = borrowedRank !== undefined && conditionRanks[option.value] < borrowedRank;
            option.checked = option.value === (conditionLabels[currentItem.borrowCondition] ? currentItem.borrowCondition : 'Good');
        });
        document.getElementById('workflowReturnNotes').value = '';
        document.getElementById('workflowLostNotes').value = '';
        messageBox.classList.add('d-none');
        showAction(startAction);
        modal.show();
    };

    window.openReturnWorkflowFromButton = (button, action = 'return') => window.openReturnWorkflow({
        loanItemId: button.dataset.itemId,
        barcode: button.dataset.barcode,
        bookTitle: button.dataset.title,
        loanCode: button.dataset.loanCode,
        memberCode: button.dataset.memberCode,
        memberName: button.dataset.memberName,
        borrowedAt: button.dataset.borrowedAt,
        dueAt: button.dataset.dueAt,
        isOverdue: button.dataset.isOverdue === 'true',
        borrowCondition: button.dataset.borrowCondition,
        copyCondition: button.dataset.copyCondition,
        renewalCount: button.dataset.renewalCount,
        maxRenewals: button.dataset.maxRenewals,
        renewalDays: button.dataset.renewalDays,
        canRenew: button.dataset.canRenew === 'true',
        renewalDisabledReason: button.dataset.renewalDisabledReason
    }, action);

    actionTabs.forEach(tab => tab.addEventListener('click', () => {
        if (!tab.disabled) showAction(tab.dataset.action);
    }));
    modalElement.addEventListener('shown.bs.modal', () => confirmButton.focus());

    confirmButton.addEventListener('click', async () => {
        if (!currentItem) return;
        const action = modalElement.querySelector('#workflowActions .active')?.dataset.action || 'return';
        if (action === 'lost' && !document.getElementById('workflowLostNotes').value.trim()) {
            document.getElementById('workflowLostNotes').focus();
            return;
        }

        const payload = new FormData();
        payload.append('__RequestVerificationToken', modalElement.querySelector('input[name="__RequestVerificationToken"]').value);
        payload.append('loanItemId', currentItem.loanItemId);
        let url;
        if (action === 'renew') {
            url = '/Returns/QuickRenew';
        } else {
            url = '/Returns/ProcessItem';
            payload.append('itemStatus', action === 'lost' ? 'Lost' : 'Returned');
            payload.append('returnCondition', action === 'return'
                ? document.querySelector('input[name="workflowCondition"]:checked')?.value || ''
                : '');
            payload.append('notes', action === 'lost'
                ? document.getElementById('workflowLostNotes').value.trim()
                : document.getElementById('workflowReturnNotes').value.trim());
        }

        confirmButton.disabled = true;
        messageBox.classList.add('d-none');
        let succeeded = false;
        try {
            const response = await fetch(url, { method: 'POST', body: payload });
            const result = await response.json();
            if (!response.ok || !result.success) throw new Error(result.message || 'Không thể xử lý sách.');
            succeeded = true;
            try {
                sessionStorage.setItem(successMessageKey, result.message || 'Đã xử lý sách thành công.');
                window.location.reload();
            } catch {
                messageBox.className = 'alert alert-success py-2 small';
                messageBox.textContent = result.message || 'Đã xử lý sách thành công.';
                messageBox.classList.remove('d-none');
                window.setTimeout(() => window.location.reload(), 1500);
            }
        } catch (error) {
            messageBox.className = 'alert alert-danger py-2 small';
            messageBox.textContent = error.message || 'Đã xảy ra lỗi khi xử lý sách.';
            messageBox.classList.remove('d-none');
        } finally {
            if (!succeeded) confirmButton.disabled = action === 'renew' && !currentItem.canRenew;
        }
    });
})();
