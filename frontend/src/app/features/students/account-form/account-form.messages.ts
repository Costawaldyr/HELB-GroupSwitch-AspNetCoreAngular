import { PASSWORD_MIN_LENGTH } from './account-form.constants';

export const FIELD_MESSAGES = {
  required: 'This field is required.',
  invalidEmail: 'Invalid e-mail address (example: first.last@helb.be).',
  passwordTooShort: `The password must contain at least ${PASSWORD_MIN_LENGTH} characters.`,
  tooLong: 'This value is too long.',
} as const;

export const FIELD_LABELS = {
  studentNumber: 'Student number',
  firstName: 'First name',
  lastName: 'Last name',
  username: 'Username',
  email: 'E-mail',
  password: 'Password',
} as const;

export const SAVE_MESSAGES = {
  duplicate: 'A value you entered is already used by another account.',
  rejected: 'The server rejected the submitted data. Correct the highlighted fields.',
  unauthorized: 'Your session has expired. Sign in again and retry.',
  forbidden: 'You are not allowed to create or edit accounts.',
  notFound: 'This item no longer exists. Refresh the list.',
  network: 'The server is unreachable. Check that the API is running and your connection.',
  server: 'The server encountered an unexpected error. Try again in a moment.',
  serverMaybeSaved:
    'The server responded with an error after processing. The account may have been created: the list will be refreshed, check before retrying.',
} as const;

export const SUCCESS_MESSAGES = {
  studentCreated: 'Student account created successfully.',
  adminCreated: 'Coordinator account created successfully.',
  studentUpdated: 'The student information has been saved.',
} as const;

export const ASSIGNMENT_MESSAGES = {
  duplicateBlock: 'This student already has a group for this block.',
} as const;
