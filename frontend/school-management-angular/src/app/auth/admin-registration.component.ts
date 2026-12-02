import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { RouterLink, Router } from '@angular/router';
import { AdminRegistrationService } from './admin-registration.service';

const matchingPasswords: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  control.get('password')?.value === control.get('confirmPassword')?.value
    ? null
    : { passwordMismatch: true };

@Component({
  selector: 'app-admin-registration',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './admin-registration.component.html',
  styleUrl: './admin-registration.component.css',
})
export class AdminRegistrationComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly registration = inject(AdminRegistrationService);
  private readonly router = inject(Router);

  readonly submitting = signal(false);
  readonly errorMessages = signal<string[]>([]);
  readonly successMessage = signal('');
  readonly form = this.formBuilder.nonNullable.group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.required, Validators.minLength(6)]],
    confirmPassword: ['', Validators.required],
  }, { validators: matchingPasswords });

  submit(): void {
    this.errorMessages.set([]);
    this.successMessage.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const values = this.form.getRawValue();
    this.submitting.set(true);
    this.registration.register({
      ...values,
      firstName: values.firstName.trim(),
      lastName: values.lastName.trim(),
      email: values.email.trim(),
    }).subscribe({
      next: () => {
        this.submitting.set(false);
        this.successMessage.set('Admin account created. Returning to the student list…');
        window.setTimeout(() => void this.router.navigateByUrl('/students'), 800);
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessages.set(this.toMessages(error));
      },
    });
  }

  private toMessages(error: HttpErrorResponse): string[] {
    if (error.status === 409) {
      return ['Registration could not be completed. Review the submitted information and try again.'];
    }

    const fieldErrors = error.error?.errors as Record<string, string[]> | undefined;
    const messages = fieldErrors ? Object.values(fieldErrors).flat() : [];
    return messages.length > 0
      ? messages
      : ['Admin account registration failed. Please review the information and try again.'];
  }
}
