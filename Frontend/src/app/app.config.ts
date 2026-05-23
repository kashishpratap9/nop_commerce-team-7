import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withFetch } from '@angular/common/http';

import { routes } from './app.routes';

/**
 * Root application configuration.
 * provideHttpClient is required by RiderAuthService to call the nopCommerce Rider Login API.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Required for RiderAuthService HTTP calls to POST /api/rider/login.
    provideHttpClient(withFetch())
  ]
};
