import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { RiderAuthService } from './rider-auth.service';

/**
 * RiderDashboardComponent
 *
 * Stub dashboard shown after successful rider login.
 * Protected by riderGuard — only reachable when session is active.
 * AC: Token/session reused; this route is only accessible after sign-in.
 */
@Component({
  selector: 'app-rider-dashboard',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div style="padding: 2rem; font-family: sans-serif;">
      <h1>Rider Dashboard</h1>
      <p>Welcome! You are logged in as a rider.</p>
      <button (click)="logout()" style="padding: 0.5rem 1rem; cursor: pointer;">
        Log out
      </button>
    </div>
  `
})
export class RiderDashboardComponent {
  constructor(
    private authService: RiderAuthService,
    private router: Router
  ) {}

  /** Clears session and navigates back to the rider login page. */
  logout(): void {
    this.authService.clearSession();
    this.router.navigateByUrl('/rider/login');
  }
}
