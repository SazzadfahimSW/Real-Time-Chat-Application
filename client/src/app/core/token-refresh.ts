import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, finalize, shareReplay, tap, throwError } from 'rxjs';
import { API_BASE } from './config';
import { Tokens } from '../domain/models';
import { Session } from './session';

@Injectable({ providedIn: 'root' })
export class TokenRefresh {
  private readonly http = inject(HttpClient);
  private readonly session = inject(Session);

  private inFlight: Observable<Tokens> | null = null;

  refresh(): Observable<Tokens> {
    if (this.inFlight) return this.inFlight;

    const accessToken = this.session.token();
    const refreshToken = this.session.refreshToken();

    if (!accessToken || !refreshToken) {
      return throwError(() => new Error('No tokens available to refresh'));
    }

    this.inFlight = this.http
      .post<Tokens>(`${API_BASE}/api/User/RefreshToken`, { accessToken, refreshToken })
      .pipe(
        tap(tokens => this.session.update(tokens)),
        finalize(() => (this.inFlight = null)),
        shareReplay({ bufferSize: 1, refCount: false })
      );

    return this.inFlight;
  }
}