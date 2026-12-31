import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { LoginResponse, MfaChallenge, UserProfile } from './auth.models';

const TOKEN_KEY = 'vortex_gov_token';
const USER_KEY = 'vortex_gov_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private readonly _user = signal<UserProfile | null>(this.readStoredUser());

  readonly token = this._token.asReadonly();
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => Boolean(this._token() && this._user()));

  /** Primeira etapa: confere a senha e devolve o desafio do segundo fator. */
  login(cpf: string, password: string) {
    return this.http.post<MfaChallenge>('/api/auth/login', { cpf, password });
  }

  /** Segunda etapa: confere o código e abre a sessão. */
  verify(mfaToken: string, code: string) {
    return this.http.post<LoginResponse>('/api/auth/mfa', { mfaToken, code }).pipe(
      tap((res) => {
        localStorage.setItem(TOKEN_KEY, res.accessToken);
        localStorage.setItem(USER_KEY, JSON.stringify(res.user));
        this._token.set(res.accessToken);
        this._user.set(res.user);
      }),
    );
  }

  hasAnyRole(roles: string[]): boolean {
    const userRoles = this._user()?.roles ?? [];
    return roles.some((r) => userRoles.includes(r));
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._token.set(null);
    this._user.set(null);
    this.router.navigate(['/login']);
  }

  private readStoredUser(): UserProfile | null {
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      return null;
    }
  }
}
