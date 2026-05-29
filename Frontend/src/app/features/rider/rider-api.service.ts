import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  RiderDashboardData,
  RiderOrderDetails,
  RiderOnboardRequest,
  RiderProfile,
  RiderSession,
  RiderStatusRequest
} from './rider.models';

/**
 * Rider API service.
 *
 * All endpoints use the existing customer auth cookie (withCredentials=true),
 * so no separate rider login token is stored on the client.
 */
@Injectable({ providedIn: 'root' })
export class RiderApiService {
  private readonly baseUrl = '/api/rider';

  constructor(private readonly http: HttpClient) {}

  getSession(): Observable<RiderSession> {
    return this.http.get<RiderSession>(`${this.baseUrl}/session`, { withCredentials: true });
  }

  checkExists(): Observable<{ exists: boolean }> {
    return this.http.get<{ exists: boolean }>(`${this.baseUrl}/exists`, { withCredentials: true });
  }

  onboard(payload: RiderOnboardRequest): Observable<{ ok: boolean; alreadyExists: boolean; redirectUrl: string; rider: RiderProfile }> {
    return this.http.post<{ ok: boolean; alreadyExists: boolean; redirectUrl: string; rider: RiderProfile }>(
      `${this.baseUrl}/onboard`,
      payload,
      { withCredentials: true }
    );
  }

  getProfile(): Observable<RiderProfile> {
    return this.http.get<RiderProfile>(`${this.baseUrl}/profile`, { withCredentials: true });
  }

  updateStatus(payload: RiderStatusRequest): Observable<{ ok: boolean; rider: RiderProfile }> {
    return this.http.patch<{ ok: boolean; rider: RiderProfile }>(`${this.baseUrl}/status`, payload, { withCredentials: true });
  }

  getDashboard(): Observable<RiderDashboardData> {
    return this.http.get<RiderDashboardData>(`${this.baseUrl}/dashboard`, { withCredentials: true });
  }

  acceptOrder(orderId: number): Observable<{ ok: boolean; orderId: number; riderId: number; deliveryOrderId: number }> {
    return this.http.post<{ ok: boolean; orderId: number; riderId: number; deliveryOrderId: number }>(
      `${this.baseUrl}/accept-order?orderId=${orderId}`,
      {},
      { withCredentials: true }
    );
  }

  rejectOrder(orderId: number): Observable<{ ok: boolean; orderId: number; riderId: number }> {
    return this.http.post<{ ok: boolean; orderId: number; riderId: number }>(
      `${this.baseUrl}/reject-order?orderId=${orderId}`,
      {},
      { withCredentials: true }
    );
  }

  getOrderDetails(orderId: number): Observable<RiderOrderDetails> {
    return this.http.get<RiderOrderDetails>(`${this.baseUrl}/orders/${orderId}`, { withCredentials: true });
  }
}
