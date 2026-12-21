(function () {
    var root = document.querySelector('[data-gb-admin-motion]');
    if (!root || !('IntersectionObserver' in window) || !Element.prototype.animate) { return; }

    var reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (reducedMotion.matches) { return; }

    var dashboard = root.querySelector('.gb-dashboard');
    var selectors = dashboard ? '[data-gb-reveal]' : [
        '.gb-admin-head',
        '.gb-admin-card',
        '.gb-panel',
        '.gb-stat',
        '.gb-quick-item',
        '.table',
        '.alert'
    ].join(',');

    var targets = (dashboard || root).querySelectorAll(selectors);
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

            var animation = target.animate([
                { opacity: .78, translate: '0 12px' },
                { opacity: 1, translate: '0 0' }
            ], {
                duration: 420,
                delay: dashboard ? Math.min(index++ * 55, 165) : 0,
                easing: 'cubic-bezier(.2, .75, .25, 1)',
                fill: 'backwards'
            });
            playing.set(target, animation);
            animation.onfinish = animation.oncancel = function () { playing.delete(target); };
        });
    }, {
        threshold: 0.12
    });

    targets.forEach(function (target) {
        observer.observe(target);
    });

    root.addEventListener('focusin', function (event) {
        playing.forEach(function (animation, target) {
            if (target.contains(event.target)) { animation.cancel(); }
        });
    });

    reducedMotion.addEventListener('change', function (event) {
        if (!event.matches) { return; }
        observer.disconnect();
        playing.forEach(function (animation) { animation.cancel(); });
    });
}());
