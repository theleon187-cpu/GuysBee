(function () {
    var root = document.querySelector('[data-gb-admin-motion]');
    if (!root) { return; }

    var menu = root.querySelector('.gb-sidebar-collapse');
    var toggle = root.querySelector('.gb-sidebar-toggle');
    if (menu && toggle && window.bootstrap) {
        root.querySelector('.gb-sidebar').addEventListener('keydown', function (event) {
            if (event.key !== 'Escape' || !menu.classList.contains('show') || !toggle.getClientRects().length) { return; }
            event.preventDefault();
            window.bootstrap.Collapse.getOrCreateInstance(menu, { toggle: false }).hide();
            toggle.focus();
        });
    }

    if (!('IntersectionObserver' in window) || !Element.prototype.animate) { return; }

    var reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (reducedMotion.matches) { return; }

    var dashboard = root.querySelector('.gb-dashboard');
    var surfaces = [
        '.gb-admin-card', '.gb-panel', '.gb-photo-tile', '.table-responsive'
    ].join(',');
    var selectors = dashboard ? '[data-gb-reveal]' :
        '.gb-admin-head, .gb-admin-section-head, .gb-admin-content > .nav-tabs, ' + surfaces;
    var targets = (dashboard || root.querySelector('.gb-admin-content')).querySelectorAll(selectors);
    if (!targets.length) { return; }

    var playing = new Map();
    var observer = new IntersectionObserver(function (entries) {
        var index = 0;
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) { return; }
            var target = entry.target;
            observer.unobserve(target);

            if (reducedMotion.matches || target.contains(document.activeElement) ||
                target.matches(':target') || target.querySelector(':target')) { return; }

            var heading = target.matches('.gb-admin-head, .gb-admin-section-head');
            var animation = target.animate([
                { opacity: heading ? .65 : .86, translate: heading ? '0 16px' : '0 10px' },
                { opacity: 1, translate: '0 0' }
            ], {
                duration: heading ? 480 : 360,
                delay: heading ? 0 : Math.min(index++ * 45, 135),
                easing: 'cubic-bezier(.2, .75, .25, 1)',
                fill: 'backwards'
            });
            playing.set(target, animation);
            animation.onfinish = animation.oncancel = function () { playing.delete(target); };
        });
    }, {
        threshold: 0
    });

    targets.forEach(function (target) {
        if (target.closest('.gb-home-admin[data-gb-motion]')) { return; }
        // Nested surfaces would otherwise move twice with the same scroll.
        if (!dashboard && target.matches(surfaces) && target.parentElement.closest(surfaces)) { return; }
        observer.observe(target);
    });

    function cancelReveals() {
        playing.forEach(function (animation) { animation.cancel(); });
    }

    root.addEventListener('focusin', function (event) {
        playing.forEach(function (animation, target) {
            if (target.contains(event.target)) { animation.cancel(); }
        });
    });

    window.addEventListener('hashchange', cancelReveals);
    reducedMotion.addEventListener('change', function (event) {
        if (!event.matches) { return; }
        observer.disconnect();
        cancelReveals();
    });
}());
