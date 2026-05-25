import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

/**
 * Response shape returned by POST /api/rider/login.
 *
 * Rider Login user story:
 *   - ok: true  → login succeeded; navigate to redirectUrl.
 *   - ok: false → login failed; display error message.
 */
export interface RiderLoginResponse {
  ok: boolean;
  redirectUrl?: string;
  error?: string;
}

/**
 * RiderAuthService
 *
 * Responsible for all HTTP communication with the nopCommerce Rider Login API.
 * Acceptance criteria covered:
 *   - Works with Angular app via API (POST /api/rider/login).
 *   - Token/session reused — the server sets a standard cookie; no JWT storage needed.
 *   - No duplicate user table — credentials validated by nopCommerce backend directly.
 */
@Injectable({
  providedIn: 'root'
})
export class RiderAuthService {
  /** Base URL for the rider API endpoints served by the WebApiFrontend plugin. */
  private readonly apiBase = '/api/rider';

  /** Session storage key for logged-in flag (avoids redundant API calls for guard). */
  private readonly sessionKey = 'rider_logged_in';

  constructor(private http: HttpClient) {}

  /**
   * Sends rider credentials to the nopCommerce backend for validation.
   * The backend checks:
   *   1. Valid email/password via standard nopCommerce login.
   *   2. User is Active.
   *   3. User has the "Rider" customer role.
   */
  login(email: string, password: string): Observable<RiderLoginResponse> {
    return this.http.post<RiderLoginResponse>(`${this.apiBase}/login`, { email, password });
  }

  /**
   * Marks the rider as authenticated in sessionStorage.
   * The real authentication is enforced server-side via the cookie set by SignInAsync.
   */
  setLoggedIn(): void {
    sessionStorage.setItem(this.sessionKey, 'true');
  }

  /**
   * Returns whether the current session is marked as a rider session.
   * This is a client-side hint only; the server enforces role checks on every API call.
   */
  isLoggedIn(): boolean {
    return sessionStorage.getItem(this.sessionKey) === 'true';
  }

  /** Clears the rider session flag on logout. */
  clearSession(): void {
    sessionStorage.removeItem(this.sessionKey);
  }
}
