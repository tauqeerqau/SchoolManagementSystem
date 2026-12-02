import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { API_BASE_URL } from '../core/api/api-url';
import { AuthenticatedUser, LoginRequest, LoginResponse, UserRole } from './authentication.models';

@Injectable({ providedIn: 'root' })
export class AuthenticationService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<{ token: string; expiresAt: number; user: AuthenticatedUser } | null>(null);
  private expirationTimer: ReturnType<typeof setTimeout> | null = null;

  readonly currentUser = computed(() => {
    return this.session()?.user ?? null;
  });

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${API_BASE_URL}/auth/login`, request).pipe(
      tap((response) => this.startSession(response)),
    );
  }

  getAccessToken(): string | null {
    this.clearExpiredSession();
    return this.session()?.token ?? null;
  }

  isAuthenticated(): boolean {
    this.clearExpiredSession();
    return this.session() !== null;
  }

  hasAnyRole(roles: readonly UserRole[]): boolean {
    const user = this.currentUser();
    return user !== null && roles.some((role) => user.roles.includes(role));
  }

  logout(): void {
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  private startSession(response: LoginResponse): void {
    const expiresAt = Date.parse(response.expiresAt);
    if (!response.accessToken || !Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      this.clearSession();
      return;
    }

    this.clearTimer();
    const { accessToken, expiresAt: _expiresAt, ...user } = response;
    this.session.set({ token: accessToken, expiresAt, user });
    this.expirationTimer = setTimeout(() => this.logout(), Math.max(0, expiresAt - Date.now()));
  }

  private clearExpiredSession(): void {
    const session = this.session();
    if (session && session.expiresAt <= Date.now()) {
      this.clearSession();
    }
  }

  private clearSession(): void {
    this.clearTimer();
    this.session.set(null);
  }

  private clearTimer(): void {
    if (this.expirationTimer !== null) {
      clearTimeout(this.expirationTimer);
      this.expirationTimer = null;
    }
  }
}
