import { Injectable, OnDestroy } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';

import { RiderApiService } from './rider-api.service';

export interface NotificationOptions {
  id: string;
  title: string;
  message: string;
  soundUrl?: string;
  data?: any;
}

export interface IncomingOrder {
  notificationId: string;
  orderId: number;
  orderTotal: string;
  shippingAddress: string;
  customerName: string;
  customerPhone: string;
  sentAtUtc: string;
  expiresInSeconds?: number;
}

@Injectable({ providedIn: 'root' })
export class RiderNotificationService implements OnDestroy {

  private shownNotifications = new Set<string>();

  private hubConnection: signalR.HubConnection | null = null;

  /**
   * Track active timers so we can clear them
   * if another rider accepts the order
   */
  private activeTimers = new Map<number, any>();


  // ─────────────────────────────────────────────────────────────
  // RXJS EVENTS
  // ─────────────────────────────────────────────────────────────

  /** New order pushed from SignalR */
  readonly newOrder$ = new Subject<IncomingOrder>();

  /** Another rider accepted */
  readonly orderAccepted$ = new Subject<number>();

  /** Server-side expiration */
  readonly orderExpired$ = new Subject<number>();

  /** Current rider accepted */
  readonly orderAcceptedByCurrentRider$ = new Subject<number>();

  /** Current rider rejected OR timeout */
  readonly orderRejected$ = new Subject<number>();


  constructor(
    private readonly riderApi: RiderApiService
  ) {}


  // ─────────────────────────────────────────────────────────────
  // SIGNALR HUB
  // ─────────────────────────────────────────────────────────────

  connectToHub(customerId: number): void {

    if (this.hubConnection) {
      return;
    }

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/rider-notifications', {
        withCredentials: true
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Warning)
      .build();


    // -----------------------------------------------------------
    // NEW ORDER
    // -----------------------------------------------------------

    this.hubConnection.on(
      'NewOrderAvailable',
      (payload: IncomingOrder) => {

        console.log(
          '[SignalR] New order received:',
          payload.orderId
        );

        this.newOrder$.next(payload);

        this.notifyRider({
          id: payload.notificationId ?? `order-${payload.orderId}`,
          title: '🛵 New Order Available!',
          message:
            `Order #${payload.orderId} — ${payload.orderTotal}` +
            `${payload.shippingAddress ? ' · ' + payload.shippingAddress : ''}`,
          data: payload
        });
      }
    );


    // -----------------------------------------------------------
    // ORDER EXPIRED FROM SERVER
    // -----------------------------------------------------------

    this.hubConnection.on(
      'OrderNotificationExpired',
      (payload: { orderId: number }) => {

        console.log(
          '[SignalR] Order expired:',
          payload.orderId
        );

        this.clearOrderTimer(payload.orderId);

        this.orderExpired$.next(payload.orderId);
      }
    );


    // -----------------------------------------------------------
    // ANOTHER RIDER ACCEPTED
    // -----------------------------------------------------------

    this.hubConnection.on(
      'OrderAlreadyAccepted',
      (payload: { orderId: number }) => {

        console.log(
          '[SignalR] Already accepted by another rider:',
          payload.orderId
        );

        this.clearOrderTimer(payload.orderId);

        this.orderAccepted$.next(payload.orderId);
      }
    );


    // -----------------------------------------------------------
    // RE-REGISTER AFTER AUTO-RECONNECT
    // After a dropped connection SignalR reconnects with a new connection ID,
    // so the server-side group membership is lost — we must re-invoke RegisterRider.
    // -----------------------------------------------------------

    this.hubConnection.onreconnected(() => {

      console.log(
        '[SignalR] Reconnected — re-registering rider',
        customerId
      );

      this.hubConnection?.invoke('RegisterRider', customerId)
        .catch(err => console.error(
          '[SignalR] Re-register after reconnect failed:',
          err
        ));
    });


    // -----------------------------------------------------------
    // START CONNECTION
    // -----------------------------------------------------------

    this.hubConnection
      .start()
      .then(() => {

        console.log(
          '[SignalR] Connected — registering rider',
          customerId
        );

        return this.hubConnection!.invoke(
          'RegisterRider',
          customerId
        );
      })
      .catch(err => {

        console.error(
          '[SignalR] Connection error:',
          err
        );

        // Clear the reference so connectToHub() can retry on next attempt.
        this.hubConnection = null;
      });
  }


  disconnectFromHub(): void {

    if (this.hubConnection) {

      // Null the reference first so the guard in connectToHub() unblocks
      // immediately — the old connection finishes stopping in the background.
      const conn = this.hubConnection;
      this.hubConnection = null;
      conn.stop().catch(() => {});
    }
  }


  ngOnDestroy(): void {

    this.disconnectFromHub();

    this.activeTimers.forEach(timer => {
      clearInterval(timer);
    });

    this.activeTimers.clear();

    this.newOrder$.complete();
    this.orderAccepted$.complete();
    this.orderExpired$.complete();
    this.orderAcceptedByCurrentRider$.complete();
    this.orderRejected$.complete();
  }


  // ─────────────────────────────────────────────────────────────
  // NOTIFICATION ENTRY
  // ─────────────────────────────────────────────────────────────

  notifyRider(options: NotificationOptions): void {

    if (this.shownNotifications.has(options.id)) {
      return;
    }

    this.shownNotifications.add(options.id);

    this.showToast(options);

    this.playSound(options.soundUrl);
  }


  // ─────────────────────────────────────────────────────────────
  // TOAST UI
  // ─────────────────────────────────────────────────────────────

  private showToast(options: NotificationOptions): void {

    const payload = options.data as IncomingOrder;

    let handled = false;

    const expiresIn =
      payload?.expiresInSeconds ?? 60;

    const expiresAt =
      Date.now() + (expiresIn * 1000);

    let remaining = expiresIn;

    const toast = document.createElement('div');

    toast.setAttribute('role', 'alert');

    toast.style.cssText = `
      position: fixed;
      top: 24px;
      right: 24px;
      z-index: 99999;
      min-width: 320px;
      max-width: 380px;
      background: linear-gradient(135deg, #1a1a2e, #16213e);
      color: #fff;
      border-left: 5px solid #f5a623;
      border-radius: 12px;
      padding: 16px 20px;
      box-shadow: 0 8px 32px rgba(0,0,0,0.4);
      font-family: 'Poppins', 'Segoe UI', sans-serif;
      animation: slideInRight 0.4s ease;
    `;

    toast.innerHTML = `
      <style>

        @keyframes slideInRight {
          from {
            opacity: 0;
            transform: translateX(120px);
          }

          to {
            opacity: 1;
            transform: translateX(0);
          }
        }

        @keyframes fadeOut {
          from {
            opacity: 1;
          }

          to {
            opacity: 0;
            transform: translateX(120px);
          }
        }

        .toast-btn {
          border: none;
          padding: 8px 14px;
          border-radius: 8px;
          cursor: pointer;
          font-weight: 600;
          transition: 0.2s ease;
        }

        .toast-btn:hover {
          transform: scale(1.03);
        }

        .accept-btn {
          background: #22c55e;
          color: white;
        }

        .reject-btn {
          background: #ef4444;
          color: white;
        }

      </style>

      <div style="
        display:flex;
        align-items:center;
        gap:10px;
        margin-bottom:6px;
      ">

        <span style="font-size:1.4rem;">🛵</span>

        <strong style="
          font-size:0.95rem;
          color:#f5a623;
        ">
          ${options.title}
        </strong>

      </div>

      <p style="
        font-size:0.85rem;
        opacity:0.9;
        margin:0;
      ">
        ${options.message}
      </p>

      <div style="
        margin-top:14px;
        display:flex;
        align-items:center;
        justify-content:space-between;
        gap:12px;
      ">

        <div style="
          font-size:0.82rem;
          opacity:0.85;
        ">
          ⏳ Auto reject in
        </div>

        <div
          id="countdown"
          style="
            min-width:42px;
            height:42px;
            border-radius:50%;
            background:#f5a623;
            color:#111;
            display:flex;
            align-items:center;
            justify-content:center;
            font-size:1rem;
            font-weight:700;
            box-shadow:0 0 10px rgba(245,166,35,0.35);
          "
        >
          ${remaining}
        </div>

      </div>

      <div style="
        display:flex;
        gap:10px;
        margin-top:16px;
      ">

        <button
          class="toast-btn accept-btn"
          id="accept-btn"
        >
          Accept
        </button>

        <button
          class="toast-btn reject-btn"
          id="reject-btn"
        >
          Reject
        </button>

      </div>

      <p style="
        font-size:0.72rem;
        opacity:0.45;
        margin-top:10px;
      ">
        ${new Date().toLocaleTimeString()}
      </p>
    `;

    document.body.appendChild(toast);

    const countdownEl =
      toast.querySelector('#countdown');


    // -----------------------------------------------------------
    // DISMISS
    // -----------------------------------------------------------

    const dismiss = () => {

      if (handled) {
        return;
      }

      handled = true;

      const existingTimer =
        this.activeTimers.get(payload.orderId);

      if (existingTimer) {

        clearInterval(existingTimer);

        this.activeTimers.delete(payload.orderId);
      }

      toast.style.animation =
        'fadeOut 0.3s ease forwards';

      setTimeout(() => {

        toast.remove();

      }, 300);
    };


    // -----------------------------------------------------------
    // ACCEPT ORDER
    // -----------------------------------------------------------

    toast
      .querySelector('#accept-btn')
      ?.addEventListener('click', () => {

        if (handled) {
          return;
        }

        console.log(
          '[Toast] Accepting order:',
          payload.orderId
        );

        this.riderApi
          .acceptOrder(payload.orderId)
          .subscribe({

            next: (response) => {

              console.log(
                '[API] Order accepted:',
                response
              );

              this.orderAcceptedByCurrentRider$
                .next(payload.orderId);

              dismiss();
            },

            error: (err) => {

              console.error(
                '[API] Accept failed:',
                err
              );
            }
          });
      });


    // -----------------------------------------------------------
    // REJECT ORDER
    // -----------------------------------------------------------

    toast
      .querySelector('#reject-btn')
      ?.addEventListener('click', () => {

        if (handled) {
          return;
        }

        console.log(
          '[Toast] Rejecting order:',
          payload.orderId
        );

        this.rejectOrder(payload.orderId, dismiss);
      });


    // -----------------------------------------------------------
    // FRONTEND TIMER
    // -----------------------------------------------------------

    const timer = setInterval(() => {

      if (handled) {
        return;
      }

      remaining = Math.max(
        0,
        Math.ceil((expiresAt - Date.now()) / 1000)
      );

      if (countdownEl) {

        countdownEl.textContent =
          remaining.toString();
      }

      // AUTO REJECT WHEN TIMER ENDS
      if (remaining <= 0) {

        clearInterval(timer);

        this.activeTimers.delete(
          payload.orderId
        );

        console.log(
          '[Toast] Timer expired → auto reject:',
          payload.orderId
        );

        this.rejectOrder(
          payload.orderId,
          dismiss
        );
      }

    }, 250);


    this.activeTimers.set(
      payload.orderId,
      timer
    );
  }


  // ─────────────────────────────────────────────────────────────
  // REJECT HELPER
  // ─────────────────────────────────────────────────────────────

  private rejectOrder(
    orderId: number,
    dismiss: () => void
  ): void {

    this.riderApi
      .rejectOrder(orderId)
      .subscribe({

        next: (response) => {

          console.log(
            '[API] Order rejected:',
            response
          );

          this.orderRejected$
            .next(orderId);

          dismiss();
        },

        error: (err) => {

          console.error(
            '[API] Reject failed:',
            err
          );

          dismiss();
        }
      });
  }


  // ─────────────────────────────────────────────────────────────
  // CLEAR TIMER
  // ─────────────────────────────────────────────────────────────

  private clearOrderTimer(orderId: number): void {

    const timer =
      this.activeTimers.get(orderId);

    if (timer) {

      clearInterval(timer);

      this.activeTimers.delete(orderId);
    }
  }


  // ─────────────────────────────────────────────────────────────
  // AUDIO
  // ─────────────────────────────────────────────────────────────

  private playSound(soundUrl?: string): void {

    if (soundUrl) {

      try {

        const audio = new Audio(soundUrl);

        audio.play()
          .catch(() => this.playBeep());

        return;

      } catch {

        // fallback to beep
      }
    }

    this.playBeep();
  }


  private playBeep(): void {

    try {

      const ctx = new AudioContext();

      const oscillator =
        ctx.createOscillator();

      const gain =
        ctx.createGain();

      oscillator.connect(gain);

      gain.connect(ctx.destination);

      oscillator.type = 'sine';

      oscillator.frequency.setValueAtTime(
        880,
        ctx.currentTime
      );

      gain.gain.setValueAtTime(
        0.4,
        ctx.currentTime
      );

      gain.gain.exponentialRampToValueAtTime(
        0.001,
        ctx.currentTime + 0.6
      );

      oscillator.start(ctx.currentTime);

      oscillator.stop(ctx.currentTime + 0.6);

    } catch {

      // ignore audio errors
    }
  }
}