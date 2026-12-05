// The Browser buttons. In Chrome and Edge they open a floating window you can put anywhere on your screen
// (see openFloatingWindow). Elsewhere they open the in-app Browser panel (see MainLayout.razor), which
// pops up at the top of the screen and stays there while you click or touch anywhere else in the app,
// and while you move between pages (data-permanent keeps it in place). Only its ✕ button closes it.
// Drag its top bar to move it, and its corner grip to resize it (mouse, finger or pen).
// Arrow keys on the grip resize it too. It keeps its place and size until the page is reloaded.
(function () {
    var MIN_W = 280, MIN_H = 200, EDGE = 8;

    var GOOGLE = 'https://www.google.com/webhp?igu=1';   // the Google address allowed inside another page
    var pipWindow = null;

    function panel() { return document.getElementById('browser-panel'); }

    // Chrome and Edge (desktop): a real window that floats above every other window on your screen.
    // Drag it anywhere, resize it from its edges; it stays in front until you close it with its ✕,
    // even while you click in the app or move between its pages.
    async function openFloatingWindow() {
        if (pipWindow && !pipWindow.closed) { pipWindow.focus(); return; }
        var p = panel();
        pipWindow = await window.documentPictureInPicture.requestWindow({ width: 560, height: 460 });
        var doc = pipWindow.document;
        doc.title = p ? p.getAttribute('aria-label') : 'Browser';
        doc.body.style.cssText = 'margin:0;height:100vh;overflow:hidden;background:#fff';
        var frame = doc.createElement('iframe');
        frame.src = GOOGLE;
        frame.title = doc.title;
        frame.style.cssText = 'display:block;width:100%;height:100%;border:0';
        doc.body.appendChild(frame);
        pipWindow.addEventListener('pagehide', function () { pipWindow = null; });
    }

    function open() {
        if ('documentPictureInPicture' in window && window.isSecureContext) {
            // Falls back to the panel inside the app if the browser refuses the window.
            openFloatingWindow().catch(openPanel);
            return true;
        }
        return openPanel();
    }

    // Other browsers (Firefox, Safari, phones): a panel inside the app instead.
    function openPanel() {
        var p = panel();
        if (!p) return false;   // no panel on this page: the button opens Google in a new tab instead
        var frame = p.querySelector('iframe');
        if (!frame.getAttribute('src')) frame.setAttribute('src', frame.dataset.src);   // load Google only on first open
        p.hidden = false;
        keepOnScreen(p);
        return true;
    }

    function close() {
        var p = panel();
        if (!p) return;
        p.hidden = true;
        p.querySelector('iframe').removeAttribute('src');   // stop the page; the next open starts fresh
    }

    // Switches from the CSS "top center" spot to an exact place, so it can be moved and sized.
    function pin(p) {
        var r = p.getBoundingClientRect();
        p.style.margin = '0';
        p.style.right = 'auto';
        p.style.left = r.left + 'px';
        p.style.top = r.top + 'px';
        p.style.width = r.width + 'px';
        p.style.height = r.height + 'px';
        return r;
    }

    function clamp(v, lo, hi) { return Math.max(lo, Math.min(v, hi)); }

    // Keeps the panel fully on screen, e.g. after the window gets smaller.
    function keepOnScreen(p) {
        if (p.hidden || !p.style.left) return;
        var w = clamp(p.offsetWidth, MIN_W, window.innerWidth - 2 * EDGE);
        var h = clamp(p.offsetHeight, MIN_H, window.innerHeight - 2 * EDGE);
        p.style.width = w + 'px';
        p.style.height = h + 'px';
        p.style.left = clamp(p.offsetLeft, EDGE, window.innerWidth - w - EDGE) + 'px';
        p.style.top = clamp(p.offsetTop, EDGE, window.innerHeight - h - EDGE) + 'px';
    }

    // Follows one mouse/finger from pointerdown until it lets go, calling move(dx, dy).
    function track(e, p, move) {
        e.preventDefault();
        var handle = e.currentTarget, x0 = e.clientX, y0 = e.clientY;
        handle.setPointerCapture(e.pointerId);
        p.classList.add('is-dragging');   // the page inside mustn't catch the pointer meanwhile

        function onMove(ev) { move(ev.clientX - x0, ev.clientY - y0); }
        function onUp() {
            p.classList.remove('is-dragging');
            handle.removeEventListener('pointermove', onMove);
            handle.removeEventListener('pointerup', onUp);
            handle.removeEventListener('pointercancel', onUp);
        }
        handle.addEventListener('pointermove', onMove);
        handle.addEventListener('pointerup', onUp);
        handle.addEventListener('pointercancel', onUp);
    }

    function startMove(e) {
        if (e.button !== 0 || e.target.closest('a, button')) return;   // the link and ✕ still work as usual
        var p = panel(), r = pin(p);
        track(e, p, function (dx, dy) {
            p.style.left = clamp(r.left + dx, EDGE, window.innerWidth - r.width - EDGE) + 'px';
            p.style.top = clamp(r.top + dy, EDGE, window.innerHeight - r.height - EDGE) + 'px';
        });
    }

    function startResize(e) {
        if (e.button !== 0) return;
        var p = panel(), r = pin(p);
        track(e, p, function (dx, dy) {
            p.style.width = clamp(r.width + dx, MIN_W, window.innerWidth - r.left - EDGE) + 'px';
            p.style.height = clamp(r.height + dy, MIN_H, window.innerHeight - r.top - EDGE) + 'px';
        });
    }

    function resizeWithKeys(e) {
        var step = e.shiftKey ? 60 : 20;
        var d = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, -step], ArrowDown: [0, step] }[e.key];
        if (!d) return;
        e.preventDefault();
        var p = panel(), r = pin(p);
        p.style.width = (r.width + d[0]) + 'px';
        p.style.height = (r.height + d[1]) + 'px';
        keepOnScreen(p);
    }

    document.addEventListener('click', function (e) {
        if (e.target.closest && e.target.closest('.browser-close')) close();
    });

    // Delegated so they keep working however the page around the panel changes.
    document.addEventListener('pointerdown', function (e) {
        if (!e.target.closest) return;
        if (e.target.closest('.browser-resize')) handleWith(e, '.browser-resize', startResize);
        else if (e.target.closest('.browser-head')) handleWith(e, '.browser-head', startMove);
    });
    document.addEventListener('keydown', function (e) {
        if (e.target.closest && e.target.closest('.browser-resize')) resizeWithKeys(e);
    });
    window.addEventListener('resize', function () { var p = panel(); if (p) keepOnScreen(p); });

    // Gives the handler the handle element as currentTarget, like a listener added on it directly.
    function handleWith(e, selector, handler) {
        var handle = e.target.closest(selector);
        handler({
            button: e.button, target: e.target, currentTarget: handle,
            clientX: e.clientX, clientY: e.clientY, pointerId: e.pointerId,
            preventDefault: function () { e.preventDefault(); }
        });
    }

    window.studyMyWayBrowser = { open: open, close: close };
})();
