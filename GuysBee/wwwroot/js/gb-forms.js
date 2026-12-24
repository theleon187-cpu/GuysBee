(function () {
    var isAdmin = document.body.classList.contains('gb-admin');
    var SELECTORS = '.gb-admin-alert, .gb-shop-notice, .gb-alert, .gb-form-errors:not(.validation-summary-valid)';

    function decorate(root) {
        root.querySelectorAll(SELECTORS).forEach(function (el) {
            if (el.hasAttribute('data-gb-toast') || !el.textContent.trim()) return;
            el.setAttribute('data-gb-toast', '');
            var isError = el.classList.contains('alert-danger') || el.classList.contains('gb-form-errors');
            var message = el.innerHTML;
            el.remove();
            openModal(message, isError);
        });
    }

    // Modale native : le focus revient automatiquement sur le bouton qui a déclenché l'action.
    function openModal(html, isError) {
        if (!window.HTMLDialogElement) return;
        var opener = document.activeElement;
        var dialog = document.createElement('dialog');
        dialog.className = 'gb-notice-dialog ' + (isError ? 'gb-notice-dialog-error' : 'gb-notice-dialog-ok');
        dialog.setAttribute('role', isError ? 'alertdialog' : 'dialog');
        var body = document.createElement('div');
        body.className = 'gb-notice-dialog-body';
        body.innerHTML = html;
        var ok = document.createElement('button');
        ok.type = 'button';
        ok.className = 'gb-notice-dialog-ok-btn';
        ok.textContent = 'OK';
        ok.addEventListener('click', function () { dialog.close(); });
        dialog.appendChild(body);
        dialog.appendChild(ok);
        dialog.addEventListener('close', function () {
            dialog.remove();
            if (opener && document.contains(opener) && opener.focus) {
                opener.focus({ preventScroll: true });
            } else if (opener && opener.id) {
                var again = document.getElementById(opener.id);
                if (again) again.focus({ preventScroll: true });
            }
        });
        document.body.appendChild(dialog);
        try {
            dialog.showModal();
        } catch (err) {
            dialog.remove();
            return;
        }
        ok.focus();
    }

    function showError(message) {
        var el = document.createElement('div');
        el.className = isAdmin ? 'alert alert-danger gb-admin-alert' : 'gb-form-errors';
        el.setAttribute('role', 'alert');
        el.textContent = message;
        document.body.appendChild(el);
        decorate(document.body);
    }

    decorate(document);

    // Les menus de l'éditeur et le recadrage photo s'ouvrent hors de la fenêtre Bootstrap : elle ne doit pas leur reprendre le focus.
    document.addEventListener('focusin', function (e) {
        if (e.target.closest && e.target.closest('.tox-tinymce-aux, .gb-crop-overlay')) { e.stopImmediatePropagation(); }
    });

    // Ferme la fenêtre de modification avant de remplacer le contenu, pour ne pas laisser la page bloquée.
    function closeModal(modal, then) {
        if (!modal || !window.bootstrap || !modal.classList.contains('show')) { then(); return; }
        modal.addEventListener('hidden.bs.modal', then, { once: true });
        window.bootstrap.Modal.getOrCreateInstance(modal).hide();
    }

    // Envoi des formulaires sans recharger la page : position et focus restent en place.
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (e.defaultPrevented || !(form instanceof HTMLFormElement)) return;
        if (form.method.toLowerCase() !== 'post') return;
        if (form.hasAttribute('data-gb-noajax') || form.querySelector('input[type=file]') || form.querySelector('textarea.gb-richtext')) return;
        if (!window.fetch || !window.DOMParser || !window.FormData) return;

        var submitter = e.submitter || null;
        var url = (submitter && submitter.hasAttribute('formaction') && submitter.formAction) || form.action;
        var data;
        try { data = new FormData(form, submitter); } catch (err) { return; }

        e.preventDefault();
        var y = window.scrollY;
        var modal = form.closest('.modal');
        var activeId = modal ? modal.getAttribute('data-gb-opener') : document.activeElement && document.activeElement.id;
        var formIndex = Array.prototype.indexOf.call(document.querySelectorAll('main form'), form);
        var btnIndex = submitter ? Array.prototype.indexOf.call(form.querySelectorAll('button, input[type=submit]'), submitter) : -1;

        fetch(url, { method: 'POST', body: data, credentials: 'same-origin' })
            .then(function (r) { return r.text().then(function (html) { return { r: r, html: html }; }); })
            .then(function (res) {
                var finalUrl = new URL(res.r.url);
                if (!res.r.ok) { showError('Une erreur est survenue. Merci de r\u00e9essayer.'); return; }
                if (finalUrl.pathname !== location.pathname) { location.href = res.r.url; return; }

                var doc = new DOMParser().parseFromString(res.html, 'text/html');
                var newMain = doc.querySelector('main');
                var main = document.querySelector('main');
                if (!newMain || !main) { location.reload(); return; }

                closeModal(modal, function () { replaceMain(main, newMain, doc); });
            })
            .catch(function () { showError('Connexion impossible. Merci de r\u00e9essayer.'); });

        function replaceMain(main, newMain, doc) {
            if (isAdmin) {
                var moduleStates = new Map(Array.from(main.querySelectorAll('details.gb-admin-module[id]'), function (module) {
                    return [module.id, module.open];
                }));
                newMain.querySelectorAll('details.gb-admin-module[id]').forEach(function (module) {
                    if (moduleStates.has(module.id)) module.open = moduleStates.get(module.id);
                });
            }
            main.innerHTML = newMain.innerHTML;
            var oldCart = document.querySelector('.gb-header .gb-cart-link');
            var newCart = doc.querySelector('.gb-header .gb-cart-link');
            if (oldCart && newCart) oldCart.replaceWith(newCart);

            var el = activeId ? document.getElementById(activeId) : null;
            if (!el && formIndex >= 0 && btnIndex >= 0) {
                var newForm = main.querySelectorAll('form')[formIndex];
                el = newForm && newForm.querySelectorAll('button, input[type=submit]')[btnIndex];
            }
            if (el) el.focus({ preventScroll: true });
            window.scrollTo(0, y);
            decorate(main);
            document.dispatchEvent(new CustomEvent('gb:content-replaced'));
        }
    });
})();

// Confirmation stylée : <form data-gb-confirm="..."> ou <button data-gb-confirm="...">
(function () {
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement) || form.hasAttribute('data-gb-confirmed')) return;
        var submitter = e.submitter || null;
        var message = (submitter && submitter.getAttribute('data-gb-confirm')) || form.getAttribute('data-gb-confirm');
        if (!message || !window.HTMLDialogElement) return;
        e.preventDefault();
        e.stopImmediatePropagation();
        openConfirm(message, function () {
            form.setAttribute('data-gb-confirmed', '');
            try { form.requestSubmit(submitter || undefined); } finally { form.removeAttribute('data-gb-confirmed'); }
        });
    }, true);

    function openConfirm(message, onOk) {
        var opener = document.activeElement;
        var dialog = document.createElement('dialog');
        dialog.className = 'gb-notice-dialog gb-notice-dialog-confirm';
        dialog.setAttribute('role', 'alertdialog');
        var body = document.createElement('div');
        body.className = 'gb-notice-dialog-body';
        body.textContent = message;
        var actions = document.createElement('div');
        actions.className = 'gb-notice-dialog-actions';
        var cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.className = 'gb-notice-dialog-cancel-btn';
        var english = document.documentElement.lang.toLowerCase().startsWith('en');
        cancel.textContent = english ? 'Cancel' : 'Annuler';
        var ok = document.createElement('button');
        ok.type = 'button';
        ok.className = 'gb-notice-dialog-ok-btn gb-notice-dialog-danger-btn';
        ok.textContent = english ? 'Delete' : 'Supprimer';
        var confirmed = false;
        cancel.addEventListener('click', function () { dialog.close(); });
        ok.addEventListener('click', function () { confirmed = true; dialog.close(); });
        actions.appendChild(cancel);
        actions.appendChild(ok);
        dialog.appendChild(body);
        dialog.appendChild(actions);
        dialog.addEventListener('close', function () {
            dialog.remove();
            if (confirmed) { onOk(); }
            else if (opener && document.contains(opener) && opener.focus) { opener.focus({ preventScroll: true }); }
        });
        document.body.appendChild(dialog);
        try { dialog.showModal(); } catch (err) { dialog.remove(); return; }
        cancel.focus();
    }
})();
