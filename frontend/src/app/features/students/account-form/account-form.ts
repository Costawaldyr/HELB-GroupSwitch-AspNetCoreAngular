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
import { AdminResponse } from '../../admins/admins.models';
import { AdminsService } from '../../admins/admins.service';
import { StudentResponse } from '../students.models';
import { StudentsService } from '../students.service';
import {
  EMAIL_MAX_LENGTH,
  NAME_MAX_LENGTH,
  PASSWORD_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
  STUDENT_NUMBER_MAX_LENGTH,
  USERNAME_MAX_LENGTH,
} from './account-form.constants';
import { FIELD_MESSAGES, SAVE_MESSAGES } from './account-form.messages';

type AccountFormField =
  'studentNumber' | 'firstName' | 'lastName' | 'username' | 'email' | 'password';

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
  readonly saved = output<void>();
  readonly cancelled = output<void>();

  private readonly dialogRef = viewChild<ElementRef<HTMLDialogElement>>('dialog');

  protected readonly userRoles = USER_ROLE;
  protected readonly selectedRole = signal<UserRole>(USER_ROLE.Student);
  protected readonly isStudent = computed(() => this.selectedRole() === USER_ROLE.Student);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');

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

    this.createAccount()
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.saved.emit(),
        error: (error: HttpErrorResponse) => this.errorMessage.set(this.toErrorMessage(error)),
      });
  }

  protected fieldError(field: AccountFormField): string | null {
    const control = this.form.controls[field];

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

  private createAccount(): Observable<StudentResponse | AdminResponse> {
    const { studentNumber, ...accountFields } = this.form.getRawValue();

    return this.isStudent()
      ? this.studentsService.create({ ...accountFields, studentNumber })
      : this.adminsService.create(accountFields);
  }

  private resetForm(): void {
    this.form.reset();
    this.selectedRole.set(USER_ROLE.Student);
    this.updateStudentNumberValidators();
    this.errorMessage.set('');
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

  private toErrorMessage(error: HttpErrorResponse): string {
    return error.status === HttpStatusCode.Conflict
      ? SAVE_MESSAGES.duplicate
      : SAVE_MESSAGES.failed;
  }
}
