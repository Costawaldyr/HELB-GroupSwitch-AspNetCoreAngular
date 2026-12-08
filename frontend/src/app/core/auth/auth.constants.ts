import { USER_ROLE, UserRole } from './auth.models';

export const AUTH_COOKIE_NAME = 'groupswitch.auth';
export const SESSION_STORAGE_KEY = 'groupswitch.session';
export const BEARER_SCHEME = 'Bearer';

export const ROLE_LABELS: Record<UserRole, string> = {
  [USER_ROLE.Student]: 'Student',
  [USER_ROLE.Admin]: 'Coordinateur',
};
