import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Session } from './session';

export const authGuard: CanActivateFn = (_route, state) => {
  const session = inject(Session);
  const router = inject(Router);

  if (session.isSignedIn()) return true;

  const returnUrl = state.url;

  return router.createUrlTree(
    ['/sign-in'],
    returnUrl && returnUrl !== '/chat' ? { queryParams: { returnUrl } } : {});
};
