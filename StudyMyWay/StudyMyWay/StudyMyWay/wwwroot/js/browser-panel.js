// The in-app Browser panel (see MainLayout.razor), opened by the Browser buttons.
// It stays on screen while you click or touch anywhere else in the app, and while you move
// between pages (data-permanent keeps it in place). Only its ✕ button closes it.
(function () {
    function panel() { return document.getElementById('browser-panel'); }

    function open() {
        var p = panel();
        if (!p) return false;   // no panel on this page: the button opens Google in a new tab instead
        var frame = p.querySelector('iframe');
        if (!frame.getAttribute('src')) frame.setAttribute('src', frame.dataset.src);   // load Google only on first open
        p.hidden = false;
        return true;
    }

    function close() {
        var p = panel();
        if (!p) return;
        p.hidden = true;
        p.querySelector('iframe').removeAttribute('src');   // stop the page; the next open starts fresh
    }

    document.addEventListener('click', function (e) {
        if (e.target.closest && e.target.closest('.browser-close')) close();
    });

    window.studyMyWayBrowser = { open: open, close: close };
})();
