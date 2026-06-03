/**
 * Product Search Bot Widget
 * Floating chat-style search widget for the storefront.
 * Calls POST /api/search-bot/search and renders up to 5 product results.
 * Hidden automatically on /rider/* pages.
 */
(function () {
    'use strict';

    if (window.location.pathname.toLowerCase().startsWith('/rider')) return;

    var widget  = document.getElementById('search-bot-widget');
    var toggle  = document.getElementById('search-bot-toggle');
    var panel   = document.getElementById('search-bot-panel');
    var close   = document.getElementById('search-bot-close');
    var input   = document.getElementById('search-bot-input');
    var submit  = document.getElementById('search-bot-submit');
    var results = document.getElementById('search-bot-results');

    if (!widget) return;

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
        panel.classList.contains('search-bot-panel--open') ? closePanel() : openPanel();
    });

    close.addEventListener('click', closePanel);

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') closePanel();
    });

    document.addEventListener('click', function (e) {
        if (!widget.contains(e.target)) closePanel();
    });

    // ── Rendering helpers ────────────────────────────────────────────────────

    function showLoading() {
        results.innerHTML =
            '<div class="search-bot-loading">' +
                '<span class="search-bot-spinner" aria-hidden="true"></span>' +
                '<span>Searching…</span>' +
            '</div>';
    }

    function showFallback() {
        results.innerHTML =
            '<p class="search-bot-fallback">I couldn\'t find anything matching that. Try different words!</p>';
    }

    function showError(msg) {
        results.innerHTML =
            '<p class="search-bot-fallback search-bot-fallback--error">' +
                (msg || 'Something went wrong. Please try again.') +
            '</p>';
    }

    function renderProducts(products) {
        if (!products || products.length === 0) { showFallback(); return; }

        var html = '<ul class="search-bot-product-list">';
        products.forEach(function (p) {
            var name        = p.name        || p.Name        || '';
            var imageUrl    = p.imageUrl    || p.ImageUrl    || '';
            var price       = p.price       || p.Price       || '';
            var description = p.description || p.Description || '';
            var productUrl  = p.productUrl  || p.ProductUrl  || '#';
            html +=
                '<li class="search-bot-product">' +
                    '<div class="search-bot-product-content">' +
                        '<img class="search-bot-product-img" src="' + escapeHtml(imageUrl) +
                            '" alt="' + escapeHtml(name) + '" loading="lazy" />' +
                        '<div class="search-bot-product-info">' +
                            '<span class="search-bot-product-name">' + escapeHtml(name) + '</span>' +
                            '<span class="search-bot-product-price">' + escapeHtml(price) + '</span>' +
                            (description ? '<span class="search-bot-product-description">' + escapeHtml(description) + '</span>' : '') +
                        '</div>' +
                    '</div>' +
                    '<a class="search-bot-view-details-btn" href="' + escapeHtml(productUrl) + '" target="_blank" rel="noopener noreferrer">' +
                        'View Details →' +
                    '</a>' +
                '</li>';
        });
        html += '</ul>';
        results.innerHTML = html;
    }

    function escapeHtml(str) {
        if (!str) return '';
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    // ── Search ───────────────────────────────────────────────────────────────

    function doSearch() {
        var query = input.value.trim();
        if (!query) { input.focus(); return; }

        submit.disabled = true;
        showLoading();

        var timeout = setTimeout(function () {
            showError('Search is taking too long. Please try again.');
            submit.disabled = false;
        }, 3000);

        // Get antiforgery token if available (nopCommerce standard)
        var headers = { 'Content-Type': 'application/json' };
        var tokenEl = document.querySelector('input[name="__RequestVerificationToken"]');
        if (tokenEl) headers['RequestVerificationToken'] = tokenEl.value;

        fetch('/api/search-bot/search', {
            method: 'POST',
            headers: headers,
            body: JSON.stringify({ prompt: query })
        })
        .then(function (res) { return res.json(); })
        .then(function (data) {
            clearTimeout(timeout);
            var products = data.products || data.Products;
            var success  = data.success  !== undefined ? data.success  : data.Success;
            if (success === false) {
                showFallback();
            } else if (!products || products.length === 0) {
                showFallback();
            } else {
                renderProducts(products);
            }
        })
        .catch(function () {
            clearTimeout(timeout);
            showError('Something went wrong. Please try again.');
        })
        .finally(function () {
            submit.disabled = false;
        });
    }

    submit.addEventListener('click', doSearch);
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') doSearch();
    });

}());

