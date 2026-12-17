// FinishLine site-wide scripts.

// Forms with data-confirm="..." ask the user before they are submitted (e.g. cancelling an enrolment).
document.addEventListener('submit', function (event) {
    const form = event.target;
    if (form instanceof HTMLFormElement && form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
        event.preventDefault();
    }
});

// Buttons with data-history-back go to the previous page (used on the error pages).
document.addEventListener('click', function (event) {
    const button = event.target.closest('[data-history-back]');
    if (button) {
        event.preventDefault();
        if (window.history.length > 1) window.history.back();
        else window.location.href = '/';
    }
});

// File inputs with data-image-upload: check the type and size before the form is sent, so the user gets
// an instant message. The API checks again - this is only for a quicker response.
document.addEventListener('submit', function (event) {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;

    const allowed = ['image/jpeg', 'image/png', 'image/webp'];
    const maxBytes = 5 * 1024 * 1024;

    form.querySelectorAll('input[type=file][data-image-upload]').forEach(function (input) {
        const error = input.parentElement.querySelector('[data-image-error]');
        const file = input.files[0];
        let message = '';
        if (file && !allowed.includes(file.type)) message = 'Please choose a JPG, PNG or WebP image.';
        else if (file && file.size > maxBytes) message = 'That image is larger than 5 MB. Please choose a smaller one.';

        if (error) {
            error.textContent = message;
            error.classList.toggle('d-none', !message);
        }
        if (message) event.preventDefault();
    });
});
