import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionData } from './session-data';
export const authenticated: CanActivateFn = () =>
  inject(SessionData).email() ? true : inject(Router).parseUrl('/login');
export const anonymous: CanActivateFn = () => {
  const session = inject(SessionData);
  return session.email() ? inject(Router).parseUrl('/' + (session.settings()?.startPage ?? 'overview')) : true;
};
