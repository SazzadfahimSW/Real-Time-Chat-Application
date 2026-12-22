import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ChatApi } from '../../../data/chat-api';

@Component({
  selector: 'app-sign-up',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './sign-up.html'
})
export class SignUp {
  private readonly api = inject(ChatApi);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    userName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    dateOfBirth: ['', Validators.required],
    password: ['', [
      Validators.required,
      Validators.minLength(8),
      Validators.pattern(/^((?=.*[a-z])(?=.*[A-Z])(?=.*\d)).+$/)
    ]]
  });

  protected submit(): void {
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);

    this.api.register(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigate(['/sign-in']),
      error: err => {
        this.busy.set(false);
        this.error.set(
          err?.status === 409 ? 'That username or email is already taken.'
          : err?.status === 400 ? 'Check the form and try again.'
          : 'Could not reach the server.');
      }
    });
  }
}