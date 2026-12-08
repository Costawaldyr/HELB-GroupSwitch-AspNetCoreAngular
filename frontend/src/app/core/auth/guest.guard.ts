import { inject } from '@angular/core';
import { CanActivateChildFn, CanActivateFn, Router } from '@angular/router';
import { APP_PATHS } from '../app-paths';
import { AuthService } from './auth.service';

/**
 * Restricts public-only routes (login, …) to unauthenticated users.
 * Authenticated users are redirected to the dashboard.
 */
export const guestGuard: CanActivateFn & CanActivateChildFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.isAuthenticated()
    ? router.parseUrl(APP_PATHS.dashboard)
    : true;
};
