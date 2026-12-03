import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionData } from './session-data';
export const authenticated: CanActivateFn = (_route, state) => {
  const session = inject(SessionData);
  if (session.email()) return true;
  if (state.url.startsWith('/households/join#')) session.pendingInvitationUrl.set(state.url);
  return inject(Router).parseUrl('/login');
};
export const anonymous: CanActivateFn = () => {
  const session = inject(SessionData);
  return session.email() ? inject(Router).parseUrl('/' + (session.settings()?.startPage ?? 'overview')) : true;
};
