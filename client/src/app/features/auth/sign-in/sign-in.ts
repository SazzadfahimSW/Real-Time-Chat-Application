import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ChatApi } from '../../../data/chat-api';
import { Session } from '../../../core/session';

@Component({
  selector: 'app-sign-in',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './sign-in.html'
})
export class SignIn {
  private readonly api = inject(ChatApi);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required]
  });

  protected submit(): void {
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set(null);

    const { userName, password } = this.form.getRawValue();

    this.api.login(userName, password).subscribe({
      next: tokens => {
        this.session.start(tokens);
        void this.router.navigate(['/chat']);
      },
      error: err => {
        this.busy.set(false);
        this.error.set(err?.status === 401
          ? 'Wrong username or password.'
          : 'Could not reach the server.');
      }
    });
  }
}