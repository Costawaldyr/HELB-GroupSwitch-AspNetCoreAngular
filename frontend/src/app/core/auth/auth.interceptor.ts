import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
  HttpStatusCode,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_LOGIN_PATH, API_URL } from '../api-config';
import { APP_PATHS } from '../app-paths';
import { BEARER_SCHEME } from './auth.constants';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const requestToSend = addTokenIfAllowed(request, authService);

  return next(requestToSend).pipe(
    catchError((error: HttpErrorResponse) => {
      if (isSessionRejected(error, request)) {
        authService.logout();
        router.navigateByUrl(APP_PATHS.login);
      }
      return throwError(() => error);
    }),
  );
};

function addTokenIfAllowed(
  request: HttpRequest<unknown>,
  authService: AuthService,
): HttpRequest<unknown> {
  const session = authService.session();
  if (session === null || !authService.isAuthenticated()) {
    return request;
  }

  if (!isProtectedApiRequest(request)) {
    return request;
  }

  return request.clone({
    setHeaders: { Authorization: `${BEARER_SCHEME} ${session.token}` },
  });
}

function isProtectedApiRequest(request: HttpRequest<unknown>): boolean {
  const isApiRequest = request.url.startsWith(`${API_URL}/api/`);
  const isLoginRequest = request.url === API_LOGIN_PATH;
  return isApiRequest && !isLoginRequest;
}

function isSessionRejected(error: HttpErrorResponse, request: HttpRequest<unknown>): boolean {
  return error.status === HttpStatusCode.Unauthorized && isProtectedApiRequest(request);
}
