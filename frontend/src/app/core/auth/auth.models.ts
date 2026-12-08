export const USER_ROLE = {
  Admin: 'Admin',
  Student: 'Student',
} as const;

export type UserRole = (typeof USER_ROLE)[keyof typeof USER_ROLE];

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  username: string;
  firstName: string;
  lastName: string;
  role: UserRole;
}
