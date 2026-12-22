import { Injectable, computed, signal } from '@angular/core';
import { Tokens } from '../domain/models';

const ACCESS_KEY = 'chat.accessToken';
const REFRESH_KEY = 'chat.refreshToken';
const USER_KEY = 'chat.userName';
const CURSOR_KEY = 'chat.cursor';

@Injectable({ providedIn: 'root' })
export class Session {
  private readonly accessToken = signal<string | null>(localStorage.getItem(ACCESS_KEY));

  readonly userName = signal<string | null>(localStorage.getItem(USER_KEY));
  readonly isSignedIn = computed(() => this.accessToken() !== null);

  token(): string | null {
    return this.accessToken();
  }

  refreshToken(): string | null {
    return localStorage.getItem(REFRESH_KEY);
  }

  start(tokens: Tokens): void {
    this.write(tokens);

    const name = nameFromToken(tokens.accessToken);

    if (name) {
      localStorage.setItem(USER_KEY, name);
      this.userName.set(name);
    }
  }

  update(tokens: Tokens): void {
    this.write(tokens);
  }

  clear(): void {
    localStorage.removeItem(ACCESS_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
    localStorage.removeItem(CURSOR_KEY);

    this.accessToken.set(null);
    this.userName.set(null);
  }

  cursor(): string | null {
    return localStorage.getItem(CURSOR_KEY);
  }

  setCursor(value: string | null): void {
    if (value) {
      localStorage.setItem(CURSOR_KEY, value);
    } else {
      localStorage.removeItem(CURSOR_KEY);
    }
  }

  private write(tokens: Tokens): void {
    localStorage.setItem(ACCESS_KEY, tokens.accessToken);
    localStorage.setItem(REFRESH_KEY, tokens.refreshToken);
    this.accessToken.set(tokens.accessToken);
  }
}

function nameFromToken(accessToken: string): string | null {
  const parts = accessToken.split('.');

  if (parts.length !== 3) return null;

  try {
    const padded = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = atob(padded.padEnd(padded.length + ((4 - (padded.length % 4)) % 4), '='));

    return JSON.parse(json)['unique_name'] ?? null;
  } catch {
    return null;
  }
}