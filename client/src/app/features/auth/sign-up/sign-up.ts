import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ChatApi } from '../../../data/chat-api';
import { DateOfBirth } from '../../../shared/date-of-birth';
import { minimumAge, passwordStrength } from '../../../shared/validators';
import { AuthLayout } from '../auth-layout';

@Component({
  selector: 'app-sign-up',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout, DateOfBirth],
  templateUrl: './sign-up.html'
})
export class SignUp {
  private readonly api = inject(ChatApi);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);

  protected readonly returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly revealed = signal(false);
  protected readonly strength = signal(0);

  protected readonly form = this.fb.nonNullable.group({
    userName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(30)]],
    email: ['', [Validators.required, Validators.email]],
    dateOfBirth: ['', [Validators.required, minimumAge(18)]],
    password: ['', [
      Validators.required,
      Validators.minLength(8),
      Validators.pattern(/^((?=.*[a-z])(?=.*[A-Z])(?=.*\d)).+$/)
    ]]
  });

  protected readonly bars = computed(() => [0, 1, 2, 3].map(i => i < this.strength()));

  constructor() {
    this.form.controls.password.valueChanges.subscribe(value =>
      this.strength.set(passwordStrength(value)));
  }

  protected get userName() {
    return this.form.controls.userName;
  }

  protected get email() {
    return this.form.controls.email;
  }

  protected get dateOfBirth() {
    return this.form.controls.dateOfBirth;
  }

  protected get password() {
    return this.form.controls.password;
  }

  protected submit(): void {
    if (this.busy()) return;

    this.form.markAllAsTouched();

    if (this.form.invalid) return;

    this.busy.set(true);
    this.error.set(null);

    this.api.register(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigate(['/sign-in'], {
        queryParams: this.returnUrl ? { returnUrl: this.returnUrl } : {}
      }),
      error: err => {
        this.busy.set(false);
        this.error.set(
          err?.status === 409 ? 'That username or email is already taken.'
          : err?.status === 400 ? 'Check the highlighted fields and try again.'
          : 'Could not reach the server. Try again in a moment.');
      }
    });
  }
}