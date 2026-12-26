import { Injectable, provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { provideRouter } from '@angular/router';
import { authGuard } from './auth.guard';
import { Session } from './session';

@Injectable()
class FakeSession {
  readonly signedIn = signal(false);
  readonly isSignedIn = () => this.signedIn();
}

function run(url: string) {
  return TestBed.runInInjectionContext(() =>
    authGuard({} as never, { url } as RouterStateSnapshot));
}

describe('authGuard', () => {
  let session: FakeSession;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        FakeSession,
        { provide: Session, useExisting: FakeSession }
      ]
    });

    session = TestBed.inject(FakeSession);
  });

  it('lets a signed in visitor through', () => {
    session.signedIn.set(true);

    expect(run('/chat')).toBe(true);
  });

  it('sends a signed out visitor to sign in', () => {
    const result = run('/chat');

    expect(result instanceof UrlTree).toBe(true);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/sign-in');
  });

  it('remembers an invite link so it survives signing in', () => {
    const result = run('/join/abc123');
    const serialized = TestBed.inject(Router).serializeUrl(result as UrlTree);

    expect(serialized).toContain('/sign-in');
    expect(serialized).toContain('returnUrl=%2Fjoin%2Fabc123');
  });

  it('does not add a return url for the default destination', () => {
    expect(TestBed.inject(Router).serializeUrl(run('/chat') as UrlTree)).toBe('/sign-in');
  });
});
