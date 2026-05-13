/*
 * Session Timeout Handler
 * - Shows a popup after 5 minutes of user inactivity
 * - Redirects to /login on expiry or when the user clicks "Login Again"
 */
(function () {
    'use strict';

    var SESSION_TIMEOUT_MS = 5 * 60 * 1000; // 5 minutes
    var WARNING_BEFORE_MS  = 30 * 1000;      // show popup 30 seconds before expiry
    var LOGIN_URL          = '/login';

    var idleTimer;
    var warningTimer;
    var $modal;

    function resetTimers() {
        clearTimeout(idleTimer);
        clearTimeout(warningTimer);

        // Show warning 30 s before session expires
        warningTimer = setTimeout(showPopup, SESSION_TIMEOUT_MS - WARNING_BEFORE_MS);

        // Hard-redirect when session actually expires
        idleTimer = setTimeout(function () {
            window.location.href = LOGIN_URL + '?sessionExpired=true';
        }, SESSION_TIMEOUT_MS);
    }

    function showPopup() {
        if ($modal) {
            $modal.fadeIn(300);
        }
    }

    function hidePopup() {
        if ($modal) {
            $modal.fadeOut(200);
        }
    }

    function bindActivityEvents() {
        $(document).on('mousemove keydown mousedown touchstart scroll', function () {
            hidePopup();
            resetTimers();
        });
    }

    function buildModal() {
        var html = [
            '<div id="session-timeout-overlay" style="display:none;position:fixed;top:0;left:0;width:100%;height:100%;',
            'background:rgba(0,0,0,0.55);z-index:99999;align-items:center;justify-content:center;">',
            '  <div style="background:#fff;border-radius:8px;padding:36px 32px;max-width:420px;width:90%;text-align:center;',
            '  box-shadow:0 8px 32px rgba(0,0,0,0.22);">',
            '    <div style="font-size:44px;margin-bottom:12px;">&#9201;</div>',
            '    <h3 style="margin:0 0 12px;font-size:20px;color:#333;">Session Expired</h3>',
            '    <p style="color:#555;margin:0 0 24px;line-height:1.6;">',
            '      Your session has expired.<br>Please log in again to continue.',
            '    </p>',
            '    <a href="' + LOGIN_URL + '" id="session-timeout-login-btn"',
            '       style="display:inline-block;padding:11px 32px;background:#e85d04;color:#fff;',
            '       border-radius:5px;text-decoration:none;font-weight:600;font-size:15px;',
            '       transition:background 0.2s;" ',
            '       onmouseover="this.style.background=\'#c94c00\'" ',
            '       onmouseout="this.style.background=\'#e85d04\'">',
            '      Login Again',
            '    </a>',
            '  </div>',
            '</div>'
        ].join('');

        $modal = $(html).appendTo('body');

        // Make the overlay flex so content is centred
        $modal.css('display', 'none');
        $modal.on('fadeIn', function () { $(this).css('display', 'flex'); });
    }

    // Override fadeIn to use flex
    $.fn.nopFadeInFlex = function (duration) {
        return this.css('opacity', 0).css('display', 'flex').animate({ opacity: 1 }, duration || 300);
    };

    function showPopup() {
        if ($modal) {
            $modal.css({ display: 'flex', opacity: 0 }).animate({ opacity: 1 }, 300);
        }
    }

    function init() {
        buildModal();
        bindActivityEvents();
        resetTimers();

        // If page loaded with ?sessionExpired=true (server-side redirect), show popup immediately
        if (window.location.search.indexOf('sessionExpired=true') !== -1) {
            showPopup();
        }
    }

    $(document).ready(init);
}());
