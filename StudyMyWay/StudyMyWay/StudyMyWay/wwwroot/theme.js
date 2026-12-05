// Light/dark mode for StudyMyWay.
// - Until the user clicks the toggle, the app follows the computer's setting (Windows dark mode).
// - After a click, the choice is remembered in this browser (localStorage).
// This file loads in <head>, before the page is drawn, so dark pages never flash white.
(function () {
    var KEY = 'studymyway-theme';
    var systemDark = window.matchMedia('(prefers-color-scheme: dark)');

    function saved() {
        try { return localStorage.getItem(KEY); } catch (e) { return null; }
    }

    function current() {
        var choice = saved();
        if (choice === 'dark' || choice === 'light') return choice;
        return systemDark.matches ? 'dark' : 'light';
    }

    // Puts data-theme on <html> (app.css reads it) and updates every toggle button's text.
    function apply() {
        var theme = current();
        document.documentElement.setAttribute('data-theme', theme);
        var buttons = document.querySelectorAll('.theme-toggle');
        for (var i = 0; i < buttons.length; i++) {
            var dark = theme === 'dark';
            buttons[i].querySelector('.theme-toggle-icon').textContent = dark ? '☀' : '☾'; // sun / moon
            // The words come from the page (data-label-*), so they're in the user's language.
            var b = buttons[i];
            b.querySelector('.theme-toggle-label').textContent =
                dark ? (b.dataset.labelLight || 'Light mode') : (b.dataset.labelDark || 'Dark mode');
            b.title = dark ? (b.dataset.titleLight || 'Switch to light mode') : (b.dataset.titleDark || 'Switch to dark mode');
        }
    }

    function toggle() {
        var next = current() === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem(KEY, next); } catch (e) { }
        apply();
    }

    window.studyMyWayTheme = { apply: apply, toggle: toggle };

    apply();                                            // right away, before the page draws
    document.addEventListener('DOMContentLoaded', apply);  // once the buttons exist
    if (systemDark.addEventListener) systemDark.addEventListener('change', apply);

    // One click handler for every toggle button, including ones Blazor adds later.
    document.addEventListener('click', function (e) {
        var button = e.target.closest && e.target.closest('.theme-toggle');
        if (button) toggle();
    });
})();
