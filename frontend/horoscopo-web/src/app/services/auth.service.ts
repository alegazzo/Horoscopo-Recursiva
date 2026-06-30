import { inject, Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { environment } from '../../environments/environment';
import type { LoginRequest, RegisterRequest, TokenDto, UserDto } from '../models/api.models';

const TOKEN_KEY = 'auth_token';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly currentUser = signal<UserDto | null>(this.loadUserFromToken());

  get token(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  get isLoggedIn(): boolean {
    return !!this.token;
  }

  register(request: RegisterRequest) {
    return this.http.post<UserDto>(`${environment.apiUrl}/auth/register`, request);
  }

  login(request: LoginRequest) {
    return this.http.post<TokenDto>(`${environment.apiUrl}/auth/login`, request).pipe(
      tap(response => {
        localStorage.setItem(TOKEN_KEY, response.accessToken);
        this.currentUser.set(response.user);
      })
    );
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.currentUser.set(null);
    this.router.navigate(['/auth/login']);
  }

  updateCurrentUser(user: UserDto): void {
    this.currentUser.set(user);
  }

  private loadUserFromToken(): UserDto | null {
    const token = localStorage.getItem(TOKEN_KEY);
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const expiry = payload.exp * 1000;
      if (Date.now() > expiry) {
        localStorage.removeItem(TOKEN_KEY);
        return null;
      }
      return {
        id: payload.sub,
        username: payload['username'] ?? '',
        email: payload['email'] ?? '',
        birthDate: '',
        zodiacSign: ''
      };
    } catch {
      localStorage.removeItem(TOKEN_KEY);
      return null;
    }
  }
}
