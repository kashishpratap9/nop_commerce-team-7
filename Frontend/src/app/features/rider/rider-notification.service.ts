import { Injectable, OnDestroy } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';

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
}

@Injectable({ providedIn: 'root' })
export class RiderNotificationService implements OnDestroy {
  private shownNotifications = new Set<string>();
  private hubConnection: signalR.HubConnection | null = null;

  /** Emits every time the server pushes a new order via SignalR */
  readonly newOrder$ = new Subject<IncomingOrder>();

  // ΓöÇΓöÇΓöÇ SignalR Hub ΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇ

  /**
   * Connect to the SignalR hub and register the rider in their group.
   * Safe to call multiple times ΓÇö skips if already connected.
   */
  connectToHub(customerId: number): void {
    if (this.hubConnection) return;

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/rider-notifications', { withCredentials: true })
      .withAutomaticReconnect({
        // Never give up ΓÇö retry indefinitely with capped backoff
        nextRetryDelayInMilliseconds: ctx =>
          Math.min(1000 * Math.pow(2, ctx.previousRetryCount), 30000)
      })
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Listen for new orders pushed by the server
    this.hubConnection.on('NewOrderAvailable', (payload: IncomingOrder) => {
      this.newOrder$.next(payload);
      this.notifyRider({
        id: payload.notificationId ?? `order-${payload.orderId}`,
        title: '≡ƒ¢╡ New Order Available!',
        message: `Order #${payload.orderId} ΓÇö ${payload.orderTotal}${payload.shippingAddress ? ' ┬╖ ' + payload.shippingAddress : ''}`,
        data: payload
      });
    });

    // Re-register into the rider group after every reconnect (server restart clears groups)
    this.hubConnection.onreconnected(() => {
      console.log('[SignalR] Reconnected ΓÇö re-registering rider', customerId);
      this.hubConnection!.invoke('RegisterRider', customerId)
        .catch(err => console.error('[SignalR] Re-registration error:', err));
    });

    this.hubConnection.onclose(err => {
      console.warn('[SignalR] Connection closed', err);
      // Manually restart if auto-reconnect is not active (edge case)
      setTimeout(() => this.startConnection(customerId), 5000);
    });

    this.startConnection(customerId);
  }

  private startConnection(customerId: number): void {
    if (!this.hubConnection || this.hubConnection.state !== signalR.HubConnectionState.Disconnected) return;

    this.hubConnection
      .start()
      .then(() => {
        console.log('[SignalR] Connected ΓÇö registering rider', customerId);
        return this.hubConnection!.invoke('RegisterRider', customerId);
      })
      .catch(err => {
        console.error('[SignalR] Connection error:', err);
        // Retry after 5 s if start() itself fails (before auto-reconnect kicks in)
        setTimeout(() => this.startConnection(customerId), 5000);
      });
  }

  disconnectFromHub(): void {
    if (this.hubConnection) {
      this.hubConnection.stop();
      this.hubConnection = null;
    }
  }

  ngOnDestroy(): void {
    this.disconnectFromHub();
    this.newOrder$.complete();
  }

  // ΓöÇΓöÇΓöÇ In-app Toast ΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇΓöÇ

  /**
   * Shows an in-app toast notification on the right side of the screen.
   */
  notifyRider(options: NotificationOptions): void {
    if (this.shownNotifications.has(options.id)) {
      return;
    }
    this.shownNotifications.add(options.id);
    this.showToast(options);
    this.playSound(options.soundUrl);
  }

  private showToast(options: NotificationOptions): void {
    const toast = document.createElement('div');
    toast.setAttribute('role', 'alert');
    toast.style.cssText = `
      position: fixed;
      top: 24px;
      right: 24px;
      z-index: 99999;
      min-width: 300px;
      max-width: 360px;
      background: linear-gradient(135deg, #1a1a2e, #16213e);
      color: #fff;
      border-left: 5px solid #f5a623;
      border-radius: 12px;
      padding: 16px 20px;
      box-shadow: 0 8px 32px rgba(0,0,0,0.4);
      font-family: 'Poppins', 'Segoe UI', sans-serif;
      animation: slideInRight 0.4s ease;
      cursor: pointer;
    `;

    toast.innerHTML = `
      <style>
        @keyframes slideInRight {
          from { opacity: 0; transform: translateX(120px); }
          to   { opacity: 1; transform: translateX(0); }
        }
        @keyframes fadeOut {
          from { opacity: 1; }
          to   { opacity: 0; transform: translateX(120px); }
        }
      </style>
      <div style="display:flex;align-items:center;gap:10px;margin-bottom:6px;">
        <span style="font-size:1.4rem;">≡ƒ¢╡</span>
        <strong style="font-size:0.95rem;color:#f5a623;">${options.title}</strong>
        <span style="margin-left:auto;font-size:1.1rem;opacity:0.6;" id="toast-close">Γ£ò</span>
      </div>
      <p style="font-size:0.85rem;opacity:0.9;margin:0;">${options.message}</p>
      <p style="font-size:0.75rem;opacity:0.5;margin-top:6px;">${new Date().toLocaleTimeString()}</p>
    `;

    document.body.appendChild(toast);

    const dismiss = () => {
      toast.style.animation = 'fadeOut 0.3s ease forwards';
      setTimeout(() => toast.remove(), 300);
    };

    toast.querySelector('#toast-close')?.addEventListener('click', dismiss);
    setTimeout(dismiss, 5000);
  }

  private playSound(soundUrl?: string): void {
    if (soundUrl) {
      try {
        const audio = new Audio(soundUrl);
        audio.play().catch(() => this.playBeep());
        return;
      } catch {
        // fall through to beep
      }
    }
    this.playBeep();
  }

  private playBeep(): void {
    try {
      const ctx = new AudioContext();
      const oscillator = ctx.createOscillator();
      const gain = ctx.createGain();
      oscillator.connect(gain);
      gain.connect(ctx.destination);
      oscillator.type = 'sine';
      oscillator.frequency.setValueAtTime(880, ctx.currentTime);
      gain.gain.setValueAtTime(0.4, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.6);
      oscillator.start(ctx.currentTime);
      oscillator.stop(ctx.currentTime + 0.6);
    } catch {
      // Ignore audio errors
    }
  }
}
