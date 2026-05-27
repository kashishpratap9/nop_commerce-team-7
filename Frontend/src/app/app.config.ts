import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';

import { routes } from './app.routes';

/**
 * Root application configuration.
 * provideHttpClient is required by rider portal services to call /api/rider/* endpoints.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // API requests are cookie-based and rely on existing customer authentication session.
    provideHttpClient()
  ]
};
