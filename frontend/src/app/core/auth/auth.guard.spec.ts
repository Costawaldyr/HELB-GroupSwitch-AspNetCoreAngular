import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { APP_PATHS } from '../app-paths';
import { authGuard } from './auth.guard';
import { AuthService } from './auth.service';

describe('authGuard', () => {
  let isAuthenticated: boolean;

  const runGuard = (url: string) =>
    TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );

  beforeEach(() => {
    isAuthenticated = false;

    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { isAuthenticated: () => isAuthenticated } },
      ],
    });
  });

  it('allows navigation when the user is authenticated', () => {
    isAuthenticated = true;

    expect(runGuard(APP_PATHS.dashboard)).toBe(true);
  });

  it('redirects to the login page with the requested url when the user is not authenticated', () => {
    const result = runGuard(APP_PATHS.dashboard);

    expect(result).toBeInstanceOf(UrlTree);
    const urlTree = result as UrlTree;
    const router = TestBed.inject(Router);
    expect(router.serializeUrl(urlTree).split('?')[0]).toBe(APP_PATHS.login);
    expect(urlTree.queryParams['returnUrl']).toBe(APP_PATHS.dashboard);
  });
});
