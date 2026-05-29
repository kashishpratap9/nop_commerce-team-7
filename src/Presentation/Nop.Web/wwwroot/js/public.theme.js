/*
** NopCommerce – Theme Toggle (EPMICMPNOP-299)
** Switches between 'light' and 'dark' themes.
** Preference persisted in localStorage under 'nopTheme'.
*/
(function () {
    'use strict';

    var STORAGE_KEY = 'nopTheme';
    var LIGHT = 'light';
    var DARK = 'dark';

    function getStoredTheme() {
        try { return localStorage.getItem(STORAGE_KEY) || LIGHT; } catch (e) { return LIGHT; }
    }

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
    }

    // Apply theme immediately to avoid flash
    applyTheme(getStoredTheme());

    window.nopToggleTheme = function () {
        var current = document.documentElement.getAttribute('data-theme') || LIGHT;
        var next = current === DARK ? LIGHT : DARK;
        applyTheme(next);
        try { localStorage.setItem(STORAGE_KEY, next); } catch (e) { }
        updateButton(next);
    };

    function updateButton(currentTheme) {
        var btn = document.getElementById('theme-toggle-btn');
        if (!btn) return;
        var icon = btn.querySelector('.theme-icon');
        var label = btn.querySelector('.theme-label');
        if (currentTheme === DARK) {
            if (icon) icon.textContent = '\u2600\uFE0F';   // ☀️
            if (label) label.textContent = 'Light';
            btn.setAttribute('aria-label', 'Switch to light theme');
        } else {
            if (icon) icon.textContent = '\uD83C\uDF19';   // 🌙
            if (label) label.textContent = 'Dark';
            btn.setAttribute('aria-label', 'Switch to dark theme');
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        updateButton(getStoredTheme());
    });
}());
