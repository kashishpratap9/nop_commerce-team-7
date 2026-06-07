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
    var savedProductIds = {};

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

    function appendConfirmation(productName) {
        var msg = document.createElement('p');
        msg.className = 'search-bot-cart-confirm';
        msg.textContent = '\u2705 ' + productName + ' added to your cart!';
        results.appendChild(msg);
        msg.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }

    function renderProducts(products) {
        if (!products || products.length === 0) { showFallback(); return; }

        var FALLBACK_IMG = '/images/thumbs/default-image_120.jpeg';
        var html = '<ul class="search-bot-product-list">';
        products.forEach(function (p) {
            var id               = p.id               || p.Id               || 0;
            var productId        = parseInt(id, 10) || 0;
            var name             = p.name             || p.Name             || '';
            var imageUrl         = p.imageUrl         || p.ImageUrl         || FALLBACK_IMG;
            var price            = p.price            || p.Price            || '';
            var productUrl       = p.productUrl       || p.ProductUrl       || '#';
            var description      = p.description      || p.Description      || '';
            var inStock          = p.inStock !== false && p.InStock !== false;
            var requiresSelection = p.requiresSelection === true || p.RequiresSelection === true;
            var addToCartUrl     = '/addproducttocart/catalog/' + id + '/1/1';
            var isSaved          = !!savedProductIds[productId];
            var wishlistUrl      = '/addproducttocart/catalog/' + productId + '/2/1';
            var heartTitle       = isSaved ? 'Saved to wishlist' : 'Save to Wishlist';

            if (description.length > 110) {
                description = description.slice(0, 110).trimEnd() + '\u2026';
            }
            html +=
                '<li class="search-bot-product">' +
                    '<article class="product-item" data-productid="' + id + '">' +
                        '<a class="search-bot-product-link" href="' + escapeHtml(productUrl) + '" target="_blank" rel="noopener noreferrer">' +
                            '<img class="search-bot-product-img"' +
                                ' src="' + escapeHtml(imageUrl) + '"' +
                                ' alt="' + escapeHtml(name) + '"' +
                                ' loading="lazy"' +
                                ' onerror="this.onerror=null;this.src=\'' + FALLBACK_IMG + '\'"' +
                            '/>' +
                            '<div class="search-bot-product-info">' +
                                '<span class="search-bot-product-name">' + escapeHtml(name) + '</span>' +
                                (description ? '<span class="search-bot-product-desc">' + escapeHtml(description) + '</span>' : '') +
                                '<span class="search-bot-product-price">' + escapeHtml(price) + '</span>' +
                            '</div>' +
                        '</a>' +
                        '<div class="search-bot-product-actions">' +
                            '<a class="search-bot-view-details-btn"' +
                                ' href="' + escapeHtml(productUrl) + '"' +
                                ' target="_blank" rel="noopener noreferrer">View Details \u2192</a>' +
                            (requiresSelection
                                ? '<a class="button-2 search-bot-select-options"' +
                                      ' href="' + escapeHtml(productUrl) + '"' +
                                      ' target="_blank" rel="noopener noreferrer">Select Options</a>'
                                : inStock
                                    ? '<button type="button"' +
                                          ' class="button-2 product-box-add-to-cart-button"' +
                                          ' data-addtocart-url="' + escapeHtml(addToCartUrl) + '"' +
                                          ' data-productid="' + id + '"' +
                                          ' data-product-name="' + escapeHtml(name) + '">Add to cart</button>'
                                    : '<button type="button" class="button-2 search-bot-out-of-stock" disabled>Out of Stock</button>'
                            ) +
                        '</div>' +
                        '</div>' +
                    '</article>' +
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

    // ── Cart-add confirmation ─────────────────────────────────────────────────
    // product-box-cart.js fires 'searchbot:cartAdded' after a successful add from
    // within the widget — show the ✅ confirmation message in the chat panel.
    document.addEventListener('searchbot:cartAdded', function (e) {
        var name = (e.detail && e.detail.productName) || 'Item';
        appendConfirmation(name);
    });

    // When product-box-cart.js opens a new tab (product has required attributes),
    // restore the notification wrapper and show an informational chatbot message.
    document.addEventListener('searchbot:productRedirect', function (e) {
        // Restore the notification wrapper if it was set but never fired.
        if (window.displayBarNotification && window.displayBarNotification._isChatbotWrapper) {
            window.displayBarNotification = window.displayBarNotification._orig;
        }
        var name = (e.detail && e.detail.productName) || 'This product';
        var msg = document.createElement('p');
        msg.className = 'search-bot-cart-confirm search-bot-cart-confirm--info';
        msg.textContent = '\uD83D\uDD17 ' + name + ' requires options — select them in the new tab to add to cart.';
        results.appendChild(msg);
        msg.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    });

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

    results.addEventListener('click', function (e) {
        var button = e.target.closest('.search-bot-wishlist-btn');
        if (!button) return;

        e.preventDefault();

        // Prompt anonymous users to sign in before attempting to save.
        var loginLink = document.querySelector('.header-links a[href^="/login"]');
        if (loginLink) {
            location.href = '/login?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
            return;
        }

        var productId = parseInt(button.getAttribute('data-productid'), 10) || 0;
        var url = button.getAttribute('data-addtowishlist-url');
        if (!productId || !url || button.disabled) return;

        button.disabled = true;

        var postData = {};
        addAntiForgeryToken(postData);

        $.ajax({
            cache: false,
            url: url,
            type: 'POST',
            data: postData,
            success: function (response) {
                if (response && response.redirect) {
                    // nopCommerce returns a login redirect for anonymous users.
                    location.href = response.redirect;
                    return;
                }

                if (response && (response.success === true || response.updatetopwishlistsectionhtml)) {
                    if (response.updatetopwishlistsectionhtml && window.AjaxCart && AjaxCart.topwishlistselector) {
                        $(AjaxCart.topwishlistselector).html(response.updatetopwishlistsectionhtml);
                    }

                    savedProductIds[productId] = true;
                    button.classList.add('is-active');
                    button.setAttribute('title', 'Saved to wishlist');
                    button.setAttribute('aria-label', 'Saved to wishlist');
                    var heart = button.querySelector('.search-bot-heart');
                    if (heart) heart.innerHTML = '&#9829;';
                    return;
                }

                if (response && response.message && /login|sign\s*in/i.test(response.message)) {
                    location.href = '/login?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
                    return;
                }

                button.disabled = false;
            },
            error: function () {
                button.disabled = false;
            }
        });
    });

}());

