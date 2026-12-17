import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';
import { APP_PATHS } from '../app-paths';
import { USER_ROLE } from './auth.models';
import { AuthService } from './auth.service';

/**
 * Restricts private routes to authenticated users.
 * Unauthenticated users are redirected to the login page, keeping the
 * requested URL in `returnUrl` so they can be sent back after login.
 */
export const authGuard: CanActivateFn & CanActivateChildFn = (_route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.isAuthenticated()
    ? true
    : router.createUrlTree([APP_PATHS.login], { queryParams: { returnUrl: state.url } });
};

export const adminGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const isAdmin = authService.session()?.role === USER_ROLE.Admin;

  return isAdmin ? true : router.createUrlTree([APP_PATHS.dashboard]);
};
