import { PASSWORD_MIN_LENGTH } from './account-form.constants';

export const FIELD_MESSAGES = {
  required: 'This field is required.',
  invalidEmail: 'Invalid email address.',
  passwordTooShort: `Password must be at least ${PASSWORD_MIN_LENGTH} characters.`,
  tooLong: 'This value is too long.',
} as const;

export const SAVE_MESSAGES = {
  duplicate: 'This username, email or student number already exists.',
  failed: 'Unable to save the account. Please try again.',
} as const;
