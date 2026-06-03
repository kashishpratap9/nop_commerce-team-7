/**
 * Product Search Bot Widget
 * Floating chat-style search widget for the storefront.
 * Calls POST /api/search-bot/search and renders up to 5 product results.
 * Hidden automatically on /rider/* pages.
 */
(function () {
    'use strict';

    var HISTORY_STORAGE_KEY = 'searchBot.chatHistory.v1';
    var MAX_HISTORY_ITEMS = 60;

    if (window.location.pathname.toLowerCase().startsWith('/rider')) return;

    var widget  = document.getElementById('search-bot-widget');
    var toggle  = document.getElementById('search-bot-toggle');
    var panel   = document.getElementById('search-bot-panel');
    var close   = document.getElementById('search-bot-close');
    var input   = document.getElementById('search-bot-input');
    var submit  = document.getElementById('search-bot-submit');
    var results = document.getElementById('search-bot-results');

    if (!widget) return;

    // Clear chat history only on full browser refresh while still using sessionStorage.
    clearHistoryIfReload();

    widget.style.display = 'flex';

    var chatHistory = loadHistory();
    var isLoading = false;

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

    // Render restored history at startup.
    renderHistory();

    // ── Session history model ────────────────────────────────────────────────

    /**
     * Chat history item model.
     * messageType: 'user' | 'bot'
     */
    function createHistoryItem(messageType, userPrompt, searchResults, botMessage) {
        return {
            messageType: messageType,
            userPrompt: userPrompt || '',
            searchResults: Array.isArray(searchResults) ? searchResults : [],
            botMessage: botMessage || '',
            timestamp: new Date().toISOString()
        };
    }

    function clearHistoryIfReload() {
        try {
            var nav = performance.getEntriesByType && performance.getEntriesByType('navigation');
            if (nav && nav.length > 0 && nav[0].type === 'reload') {
                sessionStorage.removeItem(HISTORY_STORAGE_KEY);
            }
        } catch (e) {
            // no-op
        }
    }

    function loadHistory() {
        try {
            var raw = sessionStorage.getItem(HISTORY_STORAGE_KEY);
            if (!raw) return [];
            var parsed = JSON.parse(raw);
            if (!Array.isArray(parsed)) return [];

            return parsed.filter(function (item) {
                return item && (item.messageType === 'user' || item.messageType === 'bot');
            });
        } catch (e) {
            return [];
        }
    }

    function saveHistory() {
        try {
            if (chatHistory.length > MAX_HISTORY_ITEMS) {
                chatHistory = chatHistory.slice(chatHistory.length - MAX_HISTORY_ITEMS);
            }
            sessionStorage.setItem(HISTORY_STORAGE_KEY, JSON.stringify(chatHistory));
        } catch (e) {
            // no-op
        }
    }

    function appendHistoryItem(item) {
        chatHistory.push(item);
        saveHistory();
        renderHistory();
    }

    // ── Rendering helpers ────────────────────────────────────────────────────

    function renderHistory() {
        if (!chatHistory.length && !isLoading) {
            results.innerHTML = '';
            return;
        }

        var html = '<div class="search-bot-chat-history">';

        chatHistory.forEach(function (entry) {
            if (entry.messageType === 'user') {
                html += renderUserMessage(entry);
            } else {
                html += renderBotMessage(entry);
            }
        });

        if (isLoading) {
            html +=
                '<div class="search-bot-chat-row search-bot-chat-row--bot">' +
                    '<div class="search-bot-chat-bubble search-bot-chat-bubble--bot">' +
                        '<div class="search-bot-loading">' +
                            '<span class="search-bot-spinner" aria-hidden="true"></span>' +
                            '<span>Searching...</span>' +
                        '</div>' +
                    '</div>' +
                '</div>';
        }

        html += '</div>';
        results.innerHTML = html;
        scrollHistoryToBottom();
    }

    function renderUserMessage(entry) {
        return (
            '<div class="search-bot-chat-row search-bot-chat-row--user">' +
                '<div class="search-bot-chat-bubble search-bot-chat-bubble--user">' +
                    escapeHtml(entry.userPrompt) +
                '</div>' +
            '</div>'
        );
    }

    function renderBotMessage(entry) {
        var body = '';
        if (entry.searchResults && entry.searchResults.length) {
            body = renderProductsList(entry.searchResults);
        } else {
            body =
                '<p class="search-bot-fallback' + (entry.botMessage ? '' : ' search-bot-fallback--error') + '">' +
                    escapeHtml(entry.botMessage || 'Something went wrong. Please try again.') +
                '</p>';
        }

        return (
            '<div class="search-bot-chat-row search-bot-chat-row--bot">' +
                '<div class="search-bot-chat-bubble search-bot-chat-bubble--bot">' +
                    body +
                '</div>' +
            '</div>'
        );
    }

    function renderProductsList(products) {
        var html = '<ul class="search-bot-product-list">';
        products.forEach(function (p) {
            var name       = p.name       || p.Name       || '';
            var imageUrl   = p.imageUrl   || p.ImageUrl   || '';
            var price      = p.price      || p.Price      || '';
            var productUrl = p.productUrl || p.ProductUrl || '#';
            html +=
                '<li class="search-bot-product">' +
                    '<a class="search-bot-product-link" href="' + escapeHtml(productUrl) + '">' +
                        '<img class="search-bot-product-img" src="' + escapeHtml(imageUrl) +
                            '" alt="' + escapeHtml(name) + '" loading="lazy" />' +
                        '<div class="search-bot-product-info">' +
                            '<span class="search-bot-product-name">' + escapeHtml(name) + '</span>' +
                            '<span class="search-bot-product-price">' + escapeHtml(price) + '</span>' +
                        '</div>' +
                    '</a>' +
                '</li>';
        });
        html += '</ul>';
        return html;
    }

    function scrollHistoryToBottom() {
        results.scrollTop = results.scrollHeight;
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

        appendHistoryItem(createHistoryItem('user', query, [], ''));

        submit.disabled = true;
        isLoading = true;
        renderHistory();

        var timeout = setTimeout(function () {
            isLoading = false;
            appendHistoryItem(createHistoryItem('bot', query, [], 'Search is taking too long. Please try again.'));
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

            isLoading = false;

            if (success === false) {
                appendHistoryItem(createHistoryItem('bot', query, [], 'I could not find anything matching that. Try different words!'));
            } else if (!products || products.length === 0) {
                appendHistoryItem(createHistoryItem('bot', query, [], 'I could not find anything matching that. Try different words!'));
            } else {
                appendHistoryItem(createHistoryItem('bot', query, products, ''));
            }
        })
        .catch(function () {
            clearTimeout(timeout);
            isLoading = false;
            appendHistoryItem(createHistoryItem('bot', query, [], 'Something went wrong. Please try again.'));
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

