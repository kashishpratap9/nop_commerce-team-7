import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RiderApiService } from './rider-api.service';
import { RiderDashboardData } from './rider.models';

@Component({
  selector: 'app-rider-accepted-orders',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './rider-accepted-orders.component.html',
  styleUrl: './rider-accepted-orders.component.css'
})
export class RiderAcceptedOrdersComponent implements OnInit {
  private static readonly selectedOrderStorageKey = 'rider_selected_active_order_id';

  private readonly dashboardState = signal<RiderDashboardData | null>(null);
  private readonly loadingState = signal(true);
  private readonly errorState = signal('');
  private readonly selectedOrderIdState = signal<number>(0);

  get dashboard(): RiderDashboardData | null {
    return this.dashboardState();
  }

  get loading(): boolean {
    return this.loadingState();
  }

  get errorMessage(): string {
    return this.errorState();
  }

  get selectedOrderId(): number {
    return this.selectedOrderIdState();
  }

  constructor(private readonly riderApi: RiderApiService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loadingState.set(true);
    this.errorState.set('');

    this.riderApi.getDashboard().subscribe({
      next: (result) => {
        const normalized = this.normalizeDashboard(result as unknown as Record<string, unknown>);
        this.dashboardState.set(normalized);
        this.syncSelection(normalized.activeOrderIds, normalized.activeOrderId);
        this.loadingState.set(false);
      },
      error: (error) => {
        this.loadingState.set(false);
        this.errorState.set(error?.error?.error ?? 'Unable to load accepted orders.');
      }
    });
  }

  chooseOrder(orderId: number): void {
    this.selectedOrderIdState.set(orderId);
    this.setStoredSelectedOrderId(orderId);
    window.location.href = '/rider/dashboard';
  }

  openOrderDetails(orderId: number): void {
    window.location.href = `/rider/orders/${orderId}`;
  }

  backToDashboard(): void {
    window.location.href = '/rider/dashboard';
  }

  private syncSelection(activeOrderIds: number[], fallbackOrderId: number): void {
    if (activeOrderIds.length === 0) {
      this.selectedOrderIdState.set(0);
      this.setStoredSelectedOrderId(0);
      return;
    }

    const stored = this.getStoredSelectedOrderId();
    if (stored > 0 && activeOrderIds.includes(stored)) {
      this.selectedOrderIdState.set(stored);
      return;
    }

    const fallback = fallbackOrderId > 0 ? fallbackOrderId : activeOrderIds[0];
    this.selectedOrderIdState.set(fallback);
    this.setStoredSelectedOrderId(fallback);
  }

  private getStoredSelectedOrderId(): number {
    const raw = window.localStorage.getItem(RiderAcceptedOrdersComponent.selectedOrderStorageKey);
    if (!raw) {
      return 0;
    }

    const parsed = Number(raw);
    return Number.isInteger(parsed) && parsed > 0 ? parsed : 0;
  }

  private setStoredSelectedOrderId(orderId: number): void {
    if (orderId <= 0) {
      window.localStorage.removeItem(RiderAcceptedOrdersComponent.selectedOrderStorageKey);
      return;
    }

    window.localStorage.setItem(RiderAcceptedOrdersComponent.selectedOrderStorageKey, String(orderId));
  }

  private getNumberArrayProp(raw: Record<string, unknown>, camel: string, pascal: string): number[] {
    const value = raw[camel] ?? raw[pascal];
    if (Array.isArray(value)) {
      return value.filter((v): v is number => typeof v === 'number');
    }
    return [];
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

  private normalizeDashboard(raw: Record<string, unknown>): RiderDashboardData {
    return {
      riderId: this.getNumberProp(raw, 'riderId', 'RiderId', 0),
      riderName: '',
      riderStatus: '',
      availability: false,
      isApproved: false,
      vehicleType: '',
      currentLocation: '',
      activeDeliveries: this.getNumberProp(raw, 'activeDeliveries', 'ActiveDeliveries', 0),
      activeOrderId: this.getNumberProp(raw, 'activeOrderId', 'ActiveOrderId', 0),
      activeOrderIds: this.getNumberArrayProp(raw, 'activeOrderIds', 'ActiveOrderIds'),
      availableOrders: this.getNumberProp(raw, 'availableOrders', 'AvailableOrders', 0),
      deliveredCount: this.getNumberProp(raw, 'deliveredCount', 'DeliveredCount', 0),
      earnings: this.getNumberProp(raw, 'earnings', 'Earnings', 0)
    };
  }
}
