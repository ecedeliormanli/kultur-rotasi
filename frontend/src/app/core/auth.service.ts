import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { AuthResult, User } from './account.models';

const storageKey = 'kultur-rotasi.session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

/**
 * Holds the signed-in user and the JWT from the API. The token is kept in localStorage so a reload
 * keeps the session; it is sent only to our own /api (see authInterceptor) and dropped when it expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(this.restore());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isSignedIn = computed(() => this.session() !== null);
  readonly isAdmin = computed(() => this.session()?.user.role === 'Admin');

  /** The bearer token, or null when signed out or expired. */
  token(): string | null {
    const session = this.session();
    if (!session) {
      return null;
    }
    if (Date.parse(session.expiresAt) <= Date.now()) {
      this.clear();
      return null;
    }
    return session.token;
  }

  login(email: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>('/api/auth/login', { email, password })
      .pipe(tap((result) => this.store(result)));
  }

  register(displayName: string, email: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>('/api/auth/register', { displayName, email, password })
      .pipe(tap((result) => this.store(result)));
  }

  logout(): void {
    this.clear();
    void this.router.navigateByUrl('/');
  }

  /** Called when the API answers 401: the token is no longer accepted. */
  expire(): void {
    this.clear();
    void this.router.navigate(['/login'], { queryParams: { expired: true } });
  }

  private store(result: AuthResult): void {
    const session: Session = {
      token: result.accessToken,
      expiresAt: result.expiresAt,
      user: result.user,
    };
    this.session.set(session);
    try {
      localStorage.setItem(storageKey, JSON.stringify(session));
    } catch {
      // Private mode: the session then lasts until the tab is closed
    }
  }

  private clear(): void {
    this.session.set(null);
    try {
      localStorage.removeItem(storageKey);
    } catch {
      // Nothing stored
    }
  }

  private restore(): Session | null {
    try {
      const session = JSON.parse(localStorage.getItem(storageKey) ?? 'null') as Session | null;
      return session && Date.parse(session.expiresAt) > Date.now() ? session : null;
    } catch {
      return null;
    }
  }
}
