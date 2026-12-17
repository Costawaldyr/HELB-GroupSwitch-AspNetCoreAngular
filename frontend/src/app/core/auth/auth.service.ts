import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { API_URL, API_LOGIN_PATH } from '../api-config';
import { SESSION_STORAGE_KEY } from './auth.constants';
import { LoginRequest, LoginResponse, USER_ROLE, UserRole } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessionState = signal<LoginResponse | null>(this.loadSessionFromStorage());

  readonly session = this.sessionState.asReadonly();

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${API_URL}${API_LOGIN_PATH}`, request)
      .pipe(tap((response) => this.startSession(response)));
  }

  logout(): void {
    sessionStorage.removeItem(SESSION_STORAGE_KEY);
    this.sessionState.set(null);
  }

  isAuthenticated(): boolean {
    const session = this.sessionState();
    return session !== null && !isExpired(session);
  }

  private startSession(session: LoginResponse): void {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.sessionState.set(session);
  }

  private loadSessionFromStorage(): LoginResponse | null {
    const storedValue = sessionStorage.getItem(SESSION_STORAGE_KEY);
    if (storedValue === null) {
      return null;
    }

    const session = parseStoredSession(storedValue);
    if (session === null || isExpired(session)) {
      sessionStorage.removeItem(SESSION_STORAGE_KEY);
      return null;
    }

    return session;
  }
}

function parseStoredSession(storedValue: string): LoginResponse | null {
  try {
    const parsedValue: unknown = JSON.parse(storedValue);
    return isLoginResponse(parsedValue) ? parsedValue : null;
  } catch {
    return null;
  }
}

function isLoginResponse(value: unknown): value is LoginResponse {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Record<string, unknown>;
  return (
    isNonEmptyText(candidate['token']) &&
    isNonEmptyText(candidate['expiresAtUtc']) &&
    isNonEmptyText(candidate['username']) &&
    isNonEmptyText(candidate['firstName']) &&
    isNonEmptyText(candidate['lastName']) &&
    isUserRole(candidate['role'])
  );
}

function isNonEmptyText(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0;
}

function isUserRole(value: unknown): value is UserRole {
  return Object.values(USER_ROLE).some((role) => role === value);
}

function isExpired(session: LoginResponse): boolean {
  const expiresAt = Date.parse(session.expiresAtUtc);
  return Number.isNaN(expiresAt) || expiresAt <= Date.now();
}
