import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ROLE_LABELS } from '../../../core/auth/auth.constants';
import { AuthService } from '../../../core/auth/auth.service';
import { AdminResponse } from '../admins.models';
import { AdminsService } from '../admins.service';

const PASSWORD_MIN_LENGTH = 8;

interface RightsRow {
  readonly action: string;
  readonly student: boolean;
  readonly admin: boolean;
}

interface ProblemBody {
  title?: string;
  detail?: string;
}

@Component({
  selector: 'app-accounts-page',
  imports: [ReactiveFormsModule],
  templateUrl: './accounts-page.html',
  styleUrl: './accounts-page.css',
})
export class AccountsPage {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly adminsService = inject(AdminsService);
  private readonly authService = inject(AuthService);

  protected readonly session = this.authService.session;
  protected readonly roleLabel = computed(() => {
    const current = this.session();
    return current === null ? '' : ROLE_LABELS[current.role];
  });

  protected readonly isFormOpen = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  // The API has no endpoint listing administrators: only accounts created in this session are known.
  protected readonly createdAdmins = signal<AdminResponse[]>([]);

  protected readonly form = this.formBuilder.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    username: ['', [Validators.required, Validators.maxLength(50)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)]],
  });

  // Static explanation of the roles defined by the specification; the API enforces them.
  protected readonly rights: readonly RightsRow[] = [
    { action: 'View own assignments', student: true, admin: false },
    { action: 'Create a change request for oneself', student: true, admin: false },
    { action: 'View requests of other students', student: false, admin: true },
    { action: 'Approve or refuse a request', student: false, admin: true },
    { action: 'Validate a swap cycle', student: false, admin: true },
    { action: 'Import CSV files', student: false, admin: true },
    { action: 'Edit assignments', student: false, admin: true },
    { action: 'Manage virtual categories', student: false, admin: true },
    { action: 'Export CSV / PDF', student: false, admin: true },
    { action: 'Trigger the AI analysis', student: false, admin: true },
  ];

  protected toggleForm(): void {
    this.isFormOpen.update((isOpen) => !isOpen);
    this.errorMessage.set(null);
  }

  protected isInvalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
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
    this.errorMessage.set(null);

    this.adminsService
      .create(this.form.getRawValue())
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: (admin) => {
          this.createdAdmins.update((current) => [admin, ...current]);
          this.form.reset();
          this.isFormOpen.set(false);
        },
        error: (error: HttpErrorResponse) => this.errorMessage.set(this.describe(error)),
      });
  }

  private describe(error: HttpErrorResponse): string {
    const problem = error.error as ProblemBody | null;

    if (error.status === 0) {
      return 'API unreachable: the account was not created.';
    }
    if (error.status === HttpStatusCode.Conflict) {
      return problem?.title ?? 'This username or e-mail is already used.';
    }
    if (error.status === HttpStatusCode.BadRequest) {
      return problem?.title ?? 'The data was rejected. Check the fields.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can create an account.';
    }
    return 'The account could not be created.';
  }
}
