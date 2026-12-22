import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import {
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, finalize } from 'rxjs';
import { USER_ROLE, UserRole } from '../../../core/auth/auth.models';
import { AdminsService } from '../../admins/admins.service';
import {
  InitialAssignmentRequest,
  StudentGroupOption,
  StudentResponse,
  StudyBlockOption,
} from '../students.models';
import { StudentsService } from '../students.service';
import {
  EMAIL_MAX_LENGTH,
  NAME_MAX_LENGTH,
  PASSWORD_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
  STUDENT_NUMBER_MAX_LENGTH,
  USERNAME_MAX_LENGTH,
} from './account-form.constants';
import {
  ASSIGNMENT_MESSAGES,
  FIELD_LABELS,
  FIELD_MESSAGES,
  SAVE_MESSAGES,
  SUCCESS_MESSAGES,
} from './account-form.messages';

type AccountFormField =
  'studentNumber' | 'firstName' | 'lastName' | 'username' | 'email' | 'password';

interface ProblemBody {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

const SERVER_FIELDS: Record<string, AccountFormField> = {
  studentnumber: 'studentNumber',
  firstname: 'firstName',
  lastname: 'lastName',
  username: 'username',
  email: 'email',
  password: 'password',
};

const CONFLICT_KEYWORDS: Partial<Record<AccountFormField, string>> = {
  username: 'username',
  email: 'email',
  studentNumber: 'student number',
};

interface AssignmentRow extends InitialAssignmentRequest {
  blockName: string;
  groupName: string;
}

@Component({
  selector: 'app-account-form',
  imports: [ReactiveFormsModule],
  templateUrl: './account-form.html',
  styleUrl: './account-form.css',
})
export class AccountForm {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly studentsService = inject(StudentsService);
  private readonly adminsService = inject(AdminsService);

  readonly isOpen = input(false);
  readonly student = input<StudentResponse | null>(null);
  readonly studyBlocks = input<StudyBlockOption[]>([]);
  readonly studentGroups = input<StudentGroupOption[]>([]);
  readonly saved = output<string>();
  readonly maybeSaved = output<string>();
  readonly cancelled = output<void>();

  private readonly dialogRef = viewChild<ElementRef<HTMLDialogElement>>('dialog');

  protected readonly userRoles = USER_ROLE;
  protected readonly selectedRole = signal<UserRole>(USER_ROLE.Student);
  protected readonly isStudent = computed(() => this.selectedRole() === USER_ROLE.Student);
  protected readonly isEditing = computed(() => this.student() !== null);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly serverFieldErrors = signal<Partial<Record<AccountFormField, string>>>({});

  protected readonly assignments = signal<InitialAssignmentRequest[]>([]);
  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly selectedGroupId = signal<number | null>(null);
  protected readonly assignmentError = signal<string | null>(null);

  protected readonly availableGroups = computed(() =>
    this.studentGroups().filter((group) => group.studyBlockId === this.selectedBlockId()),
  );

  protected readonly assignmentRows = computed<AssignmentRow[]>(() =>
    this.assignments().map((assignment) => ({
      ...assignment,
      blockName: this.nameOfBlock(assignment.studyBlockId),
      groupName: this.nameOfGroup(assignment.studentGroupId),
    })),
  );

  protected readonly form = this.formBuilder.group({
    studentNumber: ['', [Validators.required, Validators.maxLength(STUDENT_NUMBER_MAX_LENGTH)]],
    firstName: ['', [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]],
    lastName: ['', [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)]],
    username: ['', [Validators.required, Validators.maxLength(USERNAME_MAX_LENGTH)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(EMAIL_MAX_LENGTH)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(PASSWORD_MIN_LENGTH),
        Validators.maxLength(PASSWORD_MAX_LENGTH),
      ],
    ],
  });

  constructor() {
    effect(() => {
      const dialog = this.dialogRef()?.nativeElement;
      if (!dialog) {
        return;
      }

      if (this.isOpen()) {
        if (!dialog.open) {
          untracked(() => this.resetForm());
          dialog.showModal();
        }
      } else if (dialog.open) {
        dialog.close();
      }
    });
  }

  protected onRoleChange(role: UserRole): void {
    this.selectedRole.set(role);
    this.updateStudentNumberValidators();
  }

  protected onBlockSelected(value: string): void {
    this.selectedBlockId.set(this.toId(value));
    this.selectedGroupId.set(null);
    this.assignmentError.set(null);
  }

  protected onGroupSelected(value: string): void {
    this.selectedGroupId.set(this.toId(value));
  }

  protected addAssignment(): void {
    const studyBlockId = this.selectedBlockId();
    const studentGroupId = this.selectedGroupId();

    if (studyBlockId === null || studentGroupId === null) {
      return;
    }

    if (this.assignments().some((assignment) => assignment.studyBlockId === studyBlockId)) {
      this.assignmentError.set(ASSIGNMENT_MESSAGES.duplicateBlock);
      return;
    }

    this.assignments.update((current) => [...current, { studyBlockId, studentGroupId }]);
    this.selectedBlockId.set(null);
    this.selectedGroupId.set(null);
    this.assignmentError.set(null);
  }

  protected removeAssignment(studyBlockId: number): void {
    this.assignments.update((current) =>
      current.filter((assignment) => assignment.studyBlockId !== studyBlockId),
    );
  }

  protected onSubmit(): void {
    if (this.isSubmitting()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.serverFieldErrors.set({});

    this.saveAccount()
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.saved.emit(this.successMessage()),
        error: (error: HttpErrorResponse) => this.handleSaveError(error),
      });
  }

  protected fieldError(field: AccountFormField): string | null {
    const control = this.form.controls[field];
    const serverError = this.serverFieldErrors()[field];

    if (serverError && control.valid) {
      return serverError;
    }

    if (!control.touched || control.valid) {
      return null;
    }

    if (control.hasError('required')) {
      return FIELD_MESSAGES.required;
    }
    if (control.hasError('email')) {
      return FIELD_MESSAGES.invalidEmail;
    }
    if (control.hasError('minlength')) {
      return FIELD_MESSAGES.passwordTooShort;
    }

    return FIELD_MESSAGES.tooLong;
  }

  private successMessage(): string {
    if (this.isEditing()) {
      return SUCCESS_MESSAGES.studentUpdated;
    }
    return this.isStudent() ? SUCCESS_MESSAGES.studentCreated : SUCCESS_MESSAGES.adminCreated;
  }

  private saveAccount(): Observable<unknown> {
    const student = this.student();
    const { studentNumber, ...accountFields } = this.form.getRawValue();

    if (student !== null) {
      return this.studentsService.update(student.id, {
        studentNumber,
        firstName: accountFields.firstName,
        lastName: accountFields.lastName,
        email: accountFields.email,
      });
    }

    return this.isStudent()
      ? this.studentsService.create({
          ...accountFields,
          studentNumber,
          assignments: this.assignments(),
        })
      : this.adminsService.create(accountFields);
  }

  private resetForm(): void {
    const student = this.student();

    this.form.reset();
    this.selectedRole.set(USER_ROLE.Student);
    this.updateStudentNumberValidators();
    this.updateAccountFieldsAvailability();

    if (student !== null) {
      this.form.patchValue({
        studentNumber: student.studentNumber,
        firstName: student.firstName,
        lastName: student.lastName,
        email: student.email,
      });
    }

    this.assignments.set([]);
    this.selectedBlockId.set(null);
    this.selectedGroupId.set(null);
    this.assignmentError.set(null);
    this.errorMessage.set('');
    this.serverFieldErrors.set({});
  }

  private updateAccountFieldsAvailability(): void {
    const { username, password } = this.form.controls;

    if (this.isEditing()) {
      username.disable();
      password.disable();
    } else {
      username.enable();
      password.enable();
    }
  }

  private updateStudentNumberValidators(): void {
    const studentNumber = this.form.controls.studentNumber;

    if (this.isStudent()) {
      studentNumber.setValidators([
        Validators.required,
        Validators.maxLength(STUDENT_NUMBER_MAX_LENGTH),
      ]);
    } else {
      studentNumber.clearValidators();
    }

    studentNumber.updateValueAndValidity();
  }

  private nameOfBlock(studyBlockId: number): string {
    return this.studyBlocks().find((block) => block.id === studyBlockId)?.name ?? '';
  }

  private nameOfGroup(studentGroupId: number): string {
    return this.studentGroups().find((group) => group.id === studentGroupId)?.name ?? '';
  }

  private toId(value: string): number | null {
    return value === '' ? null : Number(value);
  }

  private handleSaveError(error: HttpErrorResponse): void {
    this.serverFieldErrors.set({});
    const problem = error.error as ProblemBody | null;

    if (error.status === 0) {
      this.errorMessage.set(SAVE_MESSAGES.network);
    } else if (error.status === HttpStatusCode.BadRequest && problem?.errors) {
      this.applyValidationErrors(problem.errors);
    } else if (error.status === HttpStatusCode.BadRequest) {
      this.errorMessage.set(problem?.title ?? problem?.detail ?? SAVE_MESSAGES.rejected);
    } else if (error.status === HttpStatusCode.Conflict) {
      this.applyConflict(problem?.title ?? problem?.detail ?? SAVE_MESSAGES.duplicate);
    } else if (error.status === HttpStatusCode.Unauthorized) {
      this.errorMessage.set(SAVE_MESSAGES.unauthorized);
    } else if (error.status === HttpStatusCode.Forbidden) {
      this.errorMessage.set(SAVE_MESSAGES.forbidden);
    } else if (error.status === HttpStatusCode.NotFound) {
      this.errorMessage.set(problem?.title ?? SAVE_MESSAGES.notFound);
    } else if (error.status >= HttpStatusCode.InternalServerError && !this.isEditing()) {
      // The API may have persisted the account before failing to build its response.
      this.maybeSaved.emit(SAVE_MESSAGES.serverMaybeSaved);
    } else {
      this.errorMessage.set(SAVE_MESSAGES.server);
    }
  }

  private applyValidationErrors(errors: Record<string, string[]>): void {
    const fieldErrors: Partial<Record<AccountFormField, string>> = {};

    for (const [serverField, messages] of Object.entries(errors)) {
      const field = SERVER_FIELDS[serverField.toLowerCase()];
      if (field !== undefined && messages.length > 0) {
        fieldErrors[field] = messages[0];
      }
    }

    this.serverFieldErrors.set(fieldErrors);
    const labels = Object.keys(fieldErrors).map((field) => FIELD_LABELS[field as AccountFormField]);
    this.errorMessage.set(
      labels.length > 0
        ? `Correct the following fields: ${labels.join(', ')}.`
        : SAVE_MESSAGES.rejected,
    );
  }

  // The API reports duplicates as "The <field> '<value>' is already used."
  private applyConflict(message: string): void {
    const lowered = message.toLowerCase();
    const field = (Object.keys(CONFLICT_KEYWORDS) as AccountFormField[]).find((key) =>
      lowered.includes(CONFLICT_KEYWORDS[key] ?? '\u0000'),
    );

    if (field !== undefined) {
      this.serverFieldErrors.set({ [field]: message });
      this.errorMessage.set(`${FIELD_LABELS[field]} already in use: ${message}`);
      return;
    }

    this.errorMessage.set(message);
  }
}
