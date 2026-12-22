import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { APP_PATHS } from '../../../core/app-paths';
import { AuthService } from '../../../core/auth/auth.service';
import { NETWORK_ERROR_STATUS, PASSWORD_MAX_LENGTH, USERNAME_MAX_LENGTH } from './login.constants';
import { LOGIN_ERROR_MESSAGES, PASSWORD_MESSAGES, USERNAME_MESSAGES } from './login.messages';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly usernameMessages = USERNAME_MESSAGES;
  protected readonly passwordMessages = PASSWORD_MESSAGES;
  protected readonly isPasswordVisible = signal(false);
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal('');

  protected readonly form = this.formBuilder.group({
    username: ['', [Validators.required, Validators.maxLength(USERNAME_MAX_LENGTH)]],
    password: ['', [Validators.required, Validators.maxLength(PASSWORD_MAX_LENGTH)]],
  });

  protected isInvalid(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && control.touched;
  }

  protected togglePasswordVisibility(): void {
    this.isPasswordVisible.update((isVisible) => !isVisible);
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

    this.authService
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl(this.getRedirectUrl()),
        error: (error: HttpErrorResponse) => this.errorMessage.set(this.toErrorMessage(error)),
      });
  }

  /** Only internal paths are accepted, to prevent open redirects (e.g. `//evil.com`). */
  private getRedirectUrl(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    const isInternalPath =
      returnUrl !== null && returnUrl.startsWith('/') && !returnUrl.startsWith('//');
    return isInternalPath ? returnUrl : APP_PATHS.dashboard;
  }

  private toErrorMessage(error: HttpErrorResponse): string {
    if (error.status === HttpStatusCode.Unauthorized) {
      return LOGIN_ERROR_MESSAGES.invalidCredentials;
    }

    if (error.status === NETWORK_ERROR_STATUS) {
      return LOGIN_ERROR_MESSAGES.serverUnavailable;
    }

    return LOGIN_ERROR_MESSAGES.unexpected;
  }
}
