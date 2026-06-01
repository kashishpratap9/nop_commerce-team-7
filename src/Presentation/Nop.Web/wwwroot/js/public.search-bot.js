/**
 * Product Search Bot Widget
 * Floating chat-style search widget for the storefront.
 * Hidden automatically on /rider/* pages.
 */
(function () {
    'use strict';

    // Do not render on rider dashboard pages
    if (window.location.pathname.toLowerCase().startsWith('/rider')) {
        return;
    }

    var widget = document.getElementById('search-bot-widget');
    var toggle = document.getElementById('search-bot-toggle');
    var panel  = document.getElementById('search-bot-panel');
    var close  = document.getElementById('search-bot-close');
    var input  = document.getElementById('search-bot-input');
    var submit = document.getElementById('search-bot-submit');

    if (!widget) return;

    // Show widget (hidden via CSS until JS runs)
    widget.style.display = 'flex';

    function openPanel() {
        panel.classList.add('search-bot-panel--open');
        toggle.setAttribute('aria-expanded', 'true');
        setTimeout(function () { input.focus(); }, 200);
    }

    function closePanel() {
        panel.classList.remove('search-bot-panel--open');
        toggle.setAttribute('aria-expanded', 'false');
    }

    toggle.addEventListener('click', function () {
        var isOpen = panel.classList.contains('search-bot-panel--open');
        isOpen ? closePanel() : openPanel();
    });

    close.addEventListener('click', closePanel);

    // Close on Escape key
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') closePanel();
    });

    // Perform search: redirect to /search?q=<query>
    function doSearch() {
        var query = input.value.trim();
        if (!query) {
            input.focus();
            return;
        }
        window.location.href = '/search?q=' + encodeURIComponent(query);
    }

    submit.addEventListener('click', doSearch);

    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') doSearch();
    });

    // Close panel when clicking outside
    document.addEventListener('click', function (e) {
        if (!widget.contains(e.target)) closePanel();
    });
}());
