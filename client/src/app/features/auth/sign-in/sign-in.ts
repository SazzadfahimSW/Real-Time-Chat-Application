import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ChatApi } from '../../../data/chat-api';
import { Session } from '../../../core/session';
import { safeReturnUrl } from '../../../core/return-url';
import { AuthLayout } from '../auth-layout';

@Component({
  selector: 'app-sign-in',
  imports: [ReactiveFormsModule, RouterLink, AuthLayout],
  templateUrl: './sign-in.html'
})
export class SignIn {
  private readonly api = inject(ChatApi);
  private readonly session = inject(Session);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);

  protected readonly returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');

  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly revealed = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required]
  });

  protected get userName() {
    return this.form.controls.userName;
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

    const { userName, password } = this.form.getRawValue();

    this.api.login(userName, password).subscribe({
      next: tokens => {
        this.session.start(tokens);
        void this.router.navigateByUrl(safeReturnUrl(this.returnUrl));
      },
      error: err => {
        this.busy.set(false);
        this.error.set(err?.status === 401
          ? 'Wrong username or password.'
          : 'Could not reach the server. Try again in a moment.');
      }
    });
  }
}