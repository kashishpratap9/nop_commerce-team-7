import { Routes } from '@angular/router';
import { RiderLoginComponent } from './features/rider/rider-login.component';
import { RiderDashboardComponent } from './features/rider/rider-dashboard.component';
import { riderGuard } from './features/rider/rider.guard';

/**
 * Application routes.
 *
 * Rider Login user story routes:
 *   /rider/login      — public login form (no guard)
 *   /rider/dashboard  — protected; requires active rider session (riderGuard)
 */
export const routes: Routes = [
  // Redirect root to rider login for now.
  { path: '', redirectTo: '/rider/login', pathMatch: 'full' },

  // Rider Login page — accessible without authentication.
  { path: 'rider/login', component: RiderLoginComponent },

  // Rider Dashboard — protected by riderGuard (AC: if NOT rider → access denied).
  { path: 'rider/dashboard', component: RiderDashboardComponent, canActivate: [riderGuard] },

  // Catch-all → redirect to rider login.
  { path: '**', redirectTo: '/rider/login' }
];
