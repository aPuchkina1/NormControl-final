(function () {
    let lastSubmitter = null;

    function escapeHtml(value) {
        const div = document.createElement('div');
        div.textContent = value || '';
        return div.innerHTML;
    }

    function setLoading(element, text, iconOnly) {
        if (!element || element.dataset.loadingActive === 'true') {
            return;
        }

        element.dataset.loadingActive = 'true';
        element.dataset.originalHtml = element.innerHTML;

        const spinnerClass = iconOnly || !text
            ? 'spinner-border spinner-border-sm'
            : 'spinner-border spinner-border-sm me-1';

        const spinner = `<span class="${spinnerClass}" role="status" aria-hidden="true"></span>`;

        element.innerHTML = iconOnly || !text
            ? spinner
            : `${spinner}<span>${escapeHtml(text)}</span>`;

        element.classList.add('btn-loading');

        if (element.tagName === 'BUTTON') {
            element.disabled = true;
        } else {
            element.classList.add('disabled');
            element.setAttribute('aria-disabled', 'true');
        }
    }

    function restoreLoading(element) {
        if (!element || element.dataset.loadingActive !== 'true') {
            return;
        }

        element.innerHTML = element.dataset.originalHtml || element.innerHTML;
        element.dataset.loadingActive = 'false';
        element.classList.remove('btn-loading', 'disabled');
        element.removeAttribute('aria-disabled');

        if (element.tagName === 'BUTTON') {
            element.disabled = false;
        }

        if (window.feather) {
            feather.replace();
        }
    }

    document.addEventListener('click', function (event) {
        const submitter = event.target.closest('button[type="submit"], input[type="submit"]');

        if (submitter) {
            lastSubmitter = submitter;
        }

        const loadingLink = event.target.closest('a[data-loading-link]');
        if (!loadingLink) {
            return;
        }

        if (loadingLink.getAttribute('aria-disabled') === 'true') {
            event.preventDefault();
            return;
        }

        setLoading(
            loadingLink,
            loadingLink.dataset.loadingText || '',
            loadingLink.dataset.loadingIconOnly === 'true');
    });

    document.addEventListener('submit', function (event) {
        const form = event.target;

        if (!form.matches('form[data-loading-form]')) {
            return;
        }

        if (typeof form.checkValidity === 'function' && !form.checkValidity()) {
            return;
        }

        const submitter = lastSubmitter && lastSubmitter.form === form
            ? lastSubmitter
            : form.querySelector('button[type="submit"][data-loading-text], button[type="submit"][data-loading-icon-only="true"], button[type="submit"]');

        if (submitter) {
            setLoading(
                submitter,
                submitter.dataset.loadingText || '',
                submitter.dataset.loadingIconOnly === 'true');
        }

        const resetDelay = Number.parseInt(form.dataset.loadingResetDelay || '0', 10);

        if (resetDelay > 0 && submitter) {
            window.setTimeout(function () {
                restoreLoading(submitter);
            }, resetDelay);
        }
    });

    document.addEventListener('DOMContentLoaded', function () {
        const pdfFrame = document.getElementById('pdfFrame');
        const pdfLoadingOverlay = document.getElementById('pdfLoadingOverlay');

        if (!pdfFrame || !pdfLoadingOverlay) {
            return;
        }

        pdfFrame.addEventListener('load', function () {
            pdfLoadingOverlay.classList.add('d-none');
        });

        window.setTimeout(function () {
            pdfLoadingOverlay.classList.add('d-none');
        }, 15000);
    });
})();