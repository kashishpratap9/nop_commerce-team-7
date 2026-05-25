import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { RiderAuthService } from './rider-auth.service';

/**
 * RiderLoginComponent
 *
 * Implements the rider login form described by the user story:
 *   - Rider logs in using standard nopCommerce email + password.
 *   - On success → navigates to /rider/dashboard.
 *   - On failure (wrong credentials, inactive account, not a rider) → shows error.
 *   - No duplicate user table; session reused via server-set cookie.
 */
@Component({
  selector: 'app-rider-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './rider-login.component.html',
  styleUrl: './rider-login.component.css'
})
export class RiderLoginComponent {
  /** Bound to the email input field. */
  email = '';

  /** Bound to the password input field. */
  password = '';

  /** Shown below the form when login fails. */
  errorMessage = '';

  /** True while the API call is in flight; disables the submit button. */
  loading = false;

  constructor(
    private authService: RiderAuthService,
    private router: Router
  ) {}

  /**
   * Called when the rider submits the login form.
   * Calls the nopCommerce Rider Login API and handles the response.
   */
  onSubmit(): void {
    // Clear previous errors.
    this.errorMessage = '';

    // Basic client-side validation before hitting the API.
    if (!this.email.trim() || !this.password.trim()) {
      this.errorMessage = 'Please enter your email and password.';
      return;
    }

    this.loading = true;

    this.authService.login(this.email.trim(), this.password).subscribe({
      next: (response) => {
        this.loading = false;

        if (response.ok) {
          // AC: Token/session reused — server cookie is now set.
          this.authService.setLoggedIn();
          // Navigate to rider dashboard.
          this.router.navigateByUrl(response.redirectUrl ?? '/rider/dashboard');
        } else {
          // AC: If NOT rider → access denied message is surfaced here.
          this.errorMessage = response.error ?? 'Login failed. Please try again.';
        }
      },
      error: () => {
        this.loading = false;
        this.errorMessage = 'Unable to connect to the server. Please try again later.';
      }
    });
  }
}
