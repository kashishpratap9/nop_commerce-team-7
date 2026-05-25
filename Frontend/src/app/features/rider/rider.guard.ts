import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { RiderAuthService } from './rider-auth.service';

/**
 * riderGuard — functional route guard.
 *
 * Acceptance criteria: If NOT rider → access denied.
 * The server is the source of truth; this guard provides the client-side redirect
 * when the session flag is absent. The backend still enforces role checks.
 */
export const riderGuard: CanActivateFn = (_route, _state) => {
  const authService = inject(RiderAuthService);
  const router = inject(Router);

  if (authService.isLoggedIn()) {
    return true;
  }

  // Not authenticated — redirect to rider login page.
  return router.createUrlTree(['/rider/login']);
};
