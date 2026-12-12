import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResult, LoginRequest, RegisterRequest } from '../models/auth.models';

const STORAGE_KEY = 'bankflow.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<AuthResult | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);

  /** Set when the session ended on its own, so the sign-in page can explain why. */
  readonly sessionExpired = signal(false);

  /** The token, or null once it has expired. */
  token(): string | null {
    const session = this.session();
    return session && Date.parse(session.expiresAtUtc) > Date.now() ? session.token : null;
  }

  isSignedIn(): boolean {
    return this.token() !== null;
  }

  login(request: LoginRequest): Observable<AuthResult> {
    return this.http.post<AuthResult>(`${environment.apiUrl}/auth/login`, request).pipe(tap((r) => this.start(r)));
  }

  register(request: RegisterRequest): Observable<AuthResult> {
    return this.http.post<AuthResult>(`${environment.apiUrl}/auth/register`, request).pipe(tap((r) => this.start(r)));
  }

  signOut(expired = false): void {
    sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    this.sessionExpired.set(expired);
    void this.router.navigateByUrl('/login');
  }

  private start(result: AuthResult): void {
    // sessionStorage, so closing the tab ends the session.
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(result));
    this.session.set(result);
    this.sessionExpired.set(false);
  }
}

function readStoredSession(): AuthResult | null {
  try {
    return JSON.parse(sessionStorage.getItem(STORAGE_KEY) ?? 'null') as AuthResult | null;
  } catch {
    return null;
  }
}
