import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, LoginRequest } from '../models/auth.models';

const TOKEN_KEY = 'admin.sessionToken';
const USER_KEY = 'admin.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/auth`;

  private readonly _token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private readonly _user = signal<AuthResponse | null>(this.readUser());

  readonly isAuthenticated = computed(() => this._token() !== null);
  readonly user = this._user.asReadonly();

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/login`, request).pipe(
      tap((res) => this.persist(res)),
    );
  }

  logout(): void {
    const token = this._token();
    if (token) {
      // Best-effort server-side invalidation; ignore failures.
      this.http.post(`${this.baseUrl}/logout`, {}, { headers: { 'X-Session-Token': token } }).subscribe({
        error: () => {},
      });
    }
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._token.set(null);
    this._user.set(null);
  }

  token(): string | null {
    return this._token();
  }

  private persist(res: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, res.sessionToken);
    localStorage.setItem(USER_KEY, JSON.stringify(res));
    this._token.set(res.sessionToken);
    this._user.set(res);
  }

  private readUser(): AuthResponse | null {
    const raw = localStorage.getItem(USER_KEY);
    return raw ? (JSON.parse(raw) as AuthResponse) : null;
  }
}
