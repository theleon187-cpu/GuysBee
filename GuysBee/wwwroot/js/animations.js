document.addEventListener('DOMContentLoaded', function () {
    var dialog = document.querySelector('[data-gb-session-dialog]');
    if (!dialog) return;
    var panels = Array.prototype.slice.call(dialog.querySelectorAll('[data-gb-session-panel]'));
    function open(id) {
        panels.forEach(function (panel) { panel.hidden = panel.getAttribute('data-gb-session-panel') !== id; });
        dialog.showModal();
    }
    document.querySelectorAll('[data-gb-session-open]').forEach(function (button) {
        button.addEventListener('click', function () { open(button.getAttribute('data-gb-session-open')); });
    });
    var openAll = document.querySelector('[data-gb-calendar-open]');
    if (openAll && panels.length) openAll.addEventListener('click', function () {
        panels.forEach(function (panel) { panel.hidden = false; });
        dialog.showModal();
    });
    var close = dialog.querySelector('[data-gb-session-close]');
    if (close) close.addEventListener('click', function () { dialog.close(); });
    dialog.addEventListener('click', function (event) { if (event.target === dialog) dialog.close(); });
});
