import { ApplicationConfig, inject, provideAppInitializer } from '@angular/core';
import { provideHttpClient, withXsrfConfiguration } from '@angular/common/http';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { routes } from './app.routes';
import { SessionData } from './core/session-data';
export const appConfig: ApplicationConfig = {
  providers: [
    provideHttpClient(withXsrfConfiguration({ cookieName: 'Szamlazo.Csrf', headerName: 'X-Szamlazo-Csrf' })),
    provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    provideAppInitializer(() => inject(SessionData).initialize()),
  ],
};
