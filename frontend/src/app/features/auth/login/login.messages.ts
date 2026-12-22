export const EMAIL_MESSAGES = {
  required: 'Please enter your email address.',
  email: 'Invalid email address.',
  maxlength: 'Email address is too long.',
} as const;

export const USERNAME_MESSAGES = {
  required: 'Please enter your username.',
  maxlength: 'Username is too long.',
} as const;

export const PASSWORD_MESSAGES = {
  required: 'Please enter your password.',
  maxlength: 'Password is too long.',
} as const;

export const LOGIN_ERROR_MESSAGES = {
  tooManyAttempts: 'Too many login attempts. Please try again later.',
  invalidCredentials: 'Incorrect username or password.',
  serverUnavailable: 'The server is unavailable. Please try again later.',
  unexpected: 'Something went wrong. Please try again.',
} as const;
