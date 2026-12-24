// Initialisation de l'éditeur visuel pour toutes les zones de texte `.gb-richtext`.
// TinyMCE est servi localement (aucun appel à un service tiers).
document.addEventListener('DOMContentLoaded', function () {
    var english = document.documentElement.lang === 'en';
    if (typeof tinymce === 'undefined') {
        var firstArea = document.querySelector('textarea.gb-richtext, textarea.gb-richtext-compact');
        if (firstArea) {
            var notice = document.createElement('p');
            notice.className = 'gb-admin-help';
            notice.setAttribute('role', 'status');
            notice.textContent = english
                ? 'The visual editor is unavailable. You can still edit and save the HTML.'
                : 'L’éditeur visuel est indisponible. Vous pouvez toujours modifier et enregistrer le HTML.';
            firstArea.insertAdjacentElement('beforebegin', notice);
        }
        return;
    }

    var canUpload = !!document.querySelector('textarea.gb-richtext[data-upload-url]');

    // Reprend les polices choisies pour le site : ce qui est vu dans l'éditeur est ce qui s'affichera.
    var fonts = window.gbEditorFonts || {};
    function fontFor(el) { return (el.dataset.font === 'brand' ? fonts.brand : null) || fonts.text || 'sans-serif'; }
    var IMG_CSS = 'img { max-width: 100%; height: auto; display: block; margin: 1rem 0; border-radius: 8px; }';
    function setupEditor(editor) {
        editor.on('init', function () {
            var el = editor.getElement();
            var css = (fonts.css || '') + IMG_CSS + (fonts.title ? ' h1, h2, h3 { font-family: ' + fonts.title + '; }' : '');
            editor.dom.addStyle(css);
            editor.getDoc().documentElement.lang = el.lang || document.documentElement.lang;
            editor.getBody().style.fontFamily = fontFor(el);
            if (el.dataset.font === 'brand') {
                var select = document.getElementById('BrandFont');
                if (select) {
                    select.addEventListener('change', function () {
                        editor.getBody().style.fontFamily = (fonts.stacks && fonts.stacks[select.value]) || fonts.brand || fonts.text || 'sans-serif';
                    });
                    select.dispatchEvent(new Event('change'));
                }
            }
        });
    }

    var full = {
        license_key: 'gpl',
        height: 420,
        min_height: 200,
        resize: true,
        menubar: false,
        branding: false,
        promotion: false,
        plugins: 'lists link image table charmap wordcount',
        toolbar: 'undo redo | blocks fontsize | bold italic underline strikethrough | forecolor backcolor | alignleft aligncenter alignright alignjustify | bullist numlist outdent indent | link ' + (canUpload ? 'image ' : '') + 'table charmap | removeformat',
        font_size_formats: '12px 14px 16px 18px 20px 24px 28px 32px 40px 48px',
        block_formats: english ? 'Paragraph=p; Heading 2=h2; Heading 3=h3; Quote=blockquote' : 'Paragraphe=p; Titre 2=h2; Titre 3=h3; Citation=blockquote',
        link_default_target: '_blank',
        relative_urls: false,
        convert_urls: false,
        // Le HTML est de toute façon assaini côté serveur avant enregistrement.
        paste_data_images: false,
        image_title: true,
        image_dimensions: false,
        images_file_types: 'jpg,jpeg,png,webp',
        automatic_uploads: true,
        images_upload_handler: function (blobInfo) {
            var area = document.querySelector('textarea.gb-richtext[data-upload-url]');
            var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
            if (!area) { return Promise.reject({ message: english ? 'Photo upload is unavailable here.' : 'Envoi de photo indisponible ici.', remove: true }); }
            var data = new FormData();
            data.append('file', blobInfo.blob(), blobInfo.filename());
            if (tokenInput) { data.append('__RequestVerificationToken', tokenInput.value); }
            return fetch(area.dataset.uploadUrl, { method: 'POST', body: data, credentials: 'same-origin' })
                .then(function (r) { return r.json().then(function (j) { return { ok: r.ok, j: j }; }); })
                .then(function (res) {
                    if (!res.ok || !res.j.location) { throw { message: res.j.error || (english ? 'Upload failed.' : 'Envoi impossible.'), remove: true }; }
                    return res.j.location;
                });
        },
        setup: setupEditor,
        content_style: 'body { font-size: 16px; line-height: 1.5; }'
    };

    var compact = {
        license_key: 'gpl',
        height: 220,
        min_height: 120,
        resize: true,
        menubar: false,
        branding: false,
        promotion: false,
        plugins: 'lists link',
        toolbar: 'fontsize | bold italic underline | forecolor backcolor | alignleft aligncenter alignright | bullist numlist | link | removeformat',
        font_size_formats: '12px 14px 16px 18px 20px 24px 28px 32px',
        link_default_target: '_blank',
        relative_urls: false,
        convert_urls: false,
        setup: setupEditor,
        content_style: 'body { font-size: 15px; line-height: 1.5; }'
    };

    function initEditors(root, inModal) {
        [['textarea.gb-richtext', full], ['textarea.gb-richtext-compact', compact]].forEach(function (kind) {
            root.querySelectorAll(kind[0]).forEach(function (area) {
                if (!!area.closest('.modal') === inModal && !tinymce.get(area.id)) {
                    tinymce.init(Object.assign({ target: area }, kind[1]));
                }
            });
        });
    }

    // TinyMCE en français, sauf si l'administration est affichée en anglais.
    if (!english) {
        var french = { language: 'fr_FR', language_url: tinymce.baseURL + '/../tinymce-i18n/langs7/fr_FR.js' };
        Object.assign(full, french);
        Object.assign(compact, french);
    }

    initEditors(document, false);
    // Dans une fenêtre, l'éditeur n'est créé qu'à son ouverture (dimensions correctes, page plus rapide).
    document.addEventListener('shown.bs.modal', function (e) { initEditors(e.target, true); });
    // Après un enregistrement sans rechargement, les zones de texte sont neuves : on recrée leurs éditeurs.
    document.addEventListener('gb:content-replaced', function () {
        tinymce.get().forEach(function (editor) {
            if (!editor.getElement().isConnected) { editor.remove(); }
        });
        initEditors(document, false);
    });
});
