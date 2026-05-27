import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import { RiderNotificationService } from './rider-notification.service';
import { CommonModule } from '@angular/common';
import { RiderApiService } from './rider-api.service';
import { RiderDashboardData } from './rider.models';

/**
 * nopCommerce rider dashboard.
 *
 * Includes profile, status toggle, earnings, active jobs, available orders,
 * delivery history highlights, and logout action.
 */
@Component({
  selector: 'app-rider-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './rider-dashboard.component.html',
  styleUrl: './rider-dashboard.component.css'
})
export class RiderDashboardComponent implements OnInit, OnDestroy {
  private readonly dashboardState = signal<RiderDashboardData | null>(null);
  private readonly loadingState = signal(true);
  private readonly statusSavingState = signal(false);
  private readonly errorMessageState = signal('');
  private readonly refreshingState = signal(false);
  private readonly lastUpdatedState = signal<string>('');
  private refreshTimer: ReturnType<typeof setInterval> | null = null;

  testNotification(): void {
    this.notificationService.notifyRider({
      id: 'manual-test-' + Date.now(),
      title: 'New Order Assigned',
      message: 'A new delivery order is waiting in your zone.',
      soundUrl: '/assets/notification.mp3',
      data: { type: 'test' }
    });
  }

  get dashboard(): RiderDashboardData | null {
    return this.dashboardState();
  }

  get loading(): boolean {
    return this.loadingState();
  }

  get statusSaving(): boolean {
    return this.statusSavingState();
  }

  get errorMessage(): string {
    return this.errorMessageState();
  }

  get refreshing(): boolean {
    return this.refreshingState();
  }

  get lastUpdated(): string {
    return this.lastUpdatedState();
  }

  constructor(
    private readonly riderApi: RiderApiService,
    private readonly notificationService: RiderNotificationService
  ) {}

  ngOnInit(): void {
    this.loadDashboard(true);
    this.refreshTimer = setInterval(() => this.loadDashboard(false), 15000);

    // Example: Trigger notification when rider logs in (customize as needed)
    // This should be called at the appropriate place after successful login or dashboard load
    setTimeout(() => {
      this.notificationService.notifyRider({
        id: 'rider-login',
        title: 'Welcome Rider!',
        message: 'You are now logged in to your dashboard.',
        soundUrl: '/assets/notification.mp3', // Place your sound file in assets
        data: { type: 'login' }
      });
    }, 1000);
  }

  ngOnDestroy(): void {
    if (this.refreshTimer) {
      clearInterval(this.refreshTimer);
      this.refreshTimer = null;
    }
  }

  manualRefresh(): void {
    this.loadDashboard(false);
  }

  loadDashboard(showLoader: boolean): void {
    if (showLoader) {
      this.loadingState.set(true);
    } else {
      this.refreshingState.set(true);
    }

    this.errorMessageState.set('');

    this.riderApi.getDashboard().subscribe({
      next: (result) => {
        this.dashboardState.set(this.normalizeDashboard(result as unknown as Record<string, unknown>));
        this.loadingState.set(false);
        this.refreshingState.set(false);
        this.lastUpdatedState.set(new Date().toLocaleTimeString());
      },
      error: (error) => {
        this.loadingState.set(false);
        this.refreshingState.set(false);
        this.errorMessageState.set(error?.error?.error ?? 'Unable to load rider dashboard.');
      }
    });
  }

  toggleOnline(): void {
    const dashboard = this.dashboardState();
    if (!dashboard || this.statusSavingState()) {
      return;
    }

    const nextOnline = dashboard.riderStatus !== 'Online';
    this.statusSavingState.set(true);

    this.riderApi
      .updateStatus({
        isOnline: nextOnline,
        availability: dashboard.availability
      })
      .subscribe({
        next: (result) => {
          const riderStatus = this.getStringProp(result.rider as unknown as Record<string, unknown>, 'riderStatus', 'RiderStatus', dashboard.riderStatus);
          this.statusSavingState.set(false);
          this.dashboardState.set({
            ...dashboard,
            riderStatus
          });
        },
        error: () => {
          this.statusSavingState.set(false);
          this.errorMessageState.set('Unable to update rider status. Please retry.');
        }
      });
  }

  toggleAvailability(): void {
    const dashboard = this.dashboardState();
    if (!dashboard || this.statusSavingState()) {
      return;
    }

    const nextAvailability = !dashboard.availability;
    this.statusSavingState.set(true);

    this.riderApi
      .updateStatus({
        isOnline: dashboard.riderStatus === 'Online',
        availability: nextAvailability
      })
      .subscribe({
        next: (result) => {
          const availability = this.getBooleanProp(result.rider as unknown as Record<string, unknown>, 'availability', 'Availability', dashboard.availability);
          this.statusSavingState.set(false);
          this.dashboardState.set({
            ...dashboard,
            availability
          });
        },
        error: () => {
          this.statusSavingState.set(false);
          this.errorMessageState.set('Unable to update availability. Please retry.');
        }
      });
  }

  logout(): void {
    window.location.href = '/logout?returnUrl=%2Frider';
  }

  backToStore(): void {
    window.location.href = '/';
  }

  private getStringProp(raw: Record<string, unknown>, camel: string, pascal: string, fallback: string): string {
    const value = raw[camel] ?? raw[pascal];
    if (typeof value === 'string') {
      return value;
    }

    return fallback;
  }

  private getNumberProp(raw: Record<string, unknown>, camel: string, pascal: string, fallback: number): number {
    const value = raw[camel] ?? raw[pascal];
    if (typeof value === 'number') {
      return value;
    }

    if (typeof value === 'string') {
      const parsed = Number(value);
      if (Number.isFinite(parsed)) {
        return parsed;
      }
    }

    return fallback;
  }

  private getBooleanProp(raw: Record<string, unknown>, camel: string, pascal: string, fallback: boolean): boolean {
    const value = raw[camel] ?? raw[pascal];
    if (typeof value === 'boolean') {
      return value;
    }

    if (typeof value === 'string') {
      return value.toLowerCase() === 'true';
    }

    return fallback;
  }

  private normalizeDashboard(raw: Record<string, unknown>): RiderDashboardData {
    return {
      riderId: this.getNumberProp(raw, 'riderId', 'RiderId', 0),
      riderName: this.getStringProp(raw, 'riderName', 'RiderName', ''),
      riderStatus: this.getStringProp(raw, 'riderStatus', 'RiderStatus', 'Offline'),
      availability: this.getBooleanProp(raw, 'availability', 'Availability', false),
      isApproved: this.getBooleanProp(raw, 'isApproved', 'IsApproved', false),
      vehicleType: this.getStringProp(raw, 'vehicleType', 'VehicleType', ''),
      currentLocation: this.getStringProp(raw, 'currentLocation', 'CurrentLocation', ''),
      activeDeliveries: this.getNumberProp(raw, 'activeDeliveries', 'ActiveDeliveries', 0),
      availableOrders: this.getNumberProp(raw, 'availableOrders', 'AvailableOrders', 0),
      deliveredCount: this.getNumberProp(raw, 'deliveredCount', 'DeliveredCount', 0),
      earnings: this.getNumberProp(raw, 'earnings', 'Earnings', 0)
    };
  }
}
