import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { HoroscopeService } from '../../services/horoscope.service';
import { AuthService } from '../../services/auth.service';
import { zodiacEmoji } from '../../models/zodiac.helpers';
import type { DashboardDto } from '../../models/api.models';

@Component({
  selector: 'app-dashboard',
  imports: [
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatIconModule,
    MatToolbarModule
  ],
  template: `
    <mat-toolbar color="primary">
      <span>⭐ Horóscopo</span>
      <span style="flex: 1"></span>
      <button mat-button routerLink="/profile">
        <mat-icon>account_circle</mat-icon> Mi perfil
      </button>
      <button mat-button (click)="logout()">
        <mat-icon>logout</mat-icon> Salir
      </button>
    </mat-toolbar>

    <div class="dashboard-container">
      @if (loading()) {
        <div class="spinner-wrapper">
          <mat-spinner />
        </div>
      } @else if (errorMessage()) {
        <mat-card class="error-card">
          <mat-card-content>
            <p>{{ errorMessage() }}</p>
            <button mat-flat-button (click)="load()">Reintentar</button>
          </mat-card-content>
        </mat-card>
      } @else if (data()) {
        <div class="dashboard-grid">
          <!-- Bienvenida -->
          <mat-card class="welcome-card">
            <mat-card-content>
              <h2>Hola, {{ data()!.username }} 👋</h2>
              <p class="date-label">{{ formatDate(data()!.date) }}</p>
            </mat-card-content>
          </mat-card>

          <!-- Signo zodiacal -->
          <mat-card class="sign-card">
            <mat-card-content>
              <div class="sign-display">
                <span class="sign-emoji">{{ emoji(data()!.zodiacSign) }}</span>
                <div>
                  <h3>{{ data()!.zodiacSign }}</h3>
                  <p class="muted">Tu signo zodiacal</p>
                </div>
              </div>
            </mat-card-content>
          </mat-card>

          <!-- Días para el cumpleaños -->
          <mat-card class="birthday-card">
            <mat-card-content>
              @if (data()!.daysUntilBirthday === 0) {
                <div class="birthday-highlight">
                  <span class="big-emoji">🎂</span>
                  <p>¡Hoy es tu cumpleaños! Felicidades 🎉</p>
                </div>
              } @else {
                <div class="birthday-highlight">
                  <span class="big-number">{{ data()!.daysUntilBirthday }}</span>
                  <p>días para tu próximo cumpleaños 🎂</p>
                </div>
              }
            </mat-card-content>
          </mat-card>

          <!-- Horóscopo del día -->
          <mat-card class="horoscope-card">
            <mat-card-header>
              <mat-card-title>Tu horóscopo de hoy</mat-card-title>
            </mat-card-header>
            <mat-card-content>
              <p class="horoscope-text">{{ data()!.horoscope }}</p>
            </mat-card-content>
          </mat-card>
        </div>
      }
    </div>
  `,
  styles: [`
    .dashboard-container {
      padding: 24px;
      max-width: 960px;
      margin: 0 auto;
    }

    .spinner-wrapper {
      display: flex;
      justify-content: center;
      padding-top: 80px;
    }

    .dashboard-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 16px;
    }

    .welcome-card { grid-column: 1 / -1; }
    .horoscope-card { grid-column: 1 / -1; }

    .welcome-card h2 { margin: 0; font-size: 1.6rem; }
    .date-label { color: var(--mat-sys-on-surface-variant); margin: 4px 0 0; }

    .sign-display {
      display: flex;
      align-items: center;
      gap: 16px;
    }
    .sign-emoji { font-size: 3rem; }
    .sign-display h3 { margin: 0; font-size: 1.4rem; }
    .muted { color: var(--mat-sys-on-surface-variant); margin: 2px 0 0; }

    .birthday-highlight {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      padding: 8px 0;
    }
    .big-number { font-size: 3.5rem; font-weight: 700; color: var(--mat-sys-primary); line-height: 1; }
    .big-emoji { font-size: 3rem; }
    .birthday-highlight p { margin: 0; text-align: center; }

    .horoscope-text { font-size: 1.05rem; line-height: 1.7; }
    .error-card { max-width: 400px; margin: 60px auto; }

    @media (max-width: 600px) {
      .dashboard-grid { grid-template-columns: 1fr; }
      .welcome-card, .horoscope-card { grid-column: 1; }
    }
  `]
})
export class DashboardComponent implements OnInit {
  private readonly horoscopeService = inject(HoroscopeService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly data = signal<DashboardDto | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.horoscopeService.getDashboard().subscribe({
      next: (d) => {
        this.data.set(d);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.errorMessage.set('No se pudo cargar el horóscopo. Verificá tu conexión.');
      }
    });
  }

  logout(): void {
    this.authService.logout();
  }

  emoji(sign: string): string {
    return zodiacEmoji(sign);
  }

  formatDate(date: string): string {
    return new Date(date + 'T12:00:00').toLocaleDateString('es-AR', {
      weekday: 'long', year: 'numeric', month: 'long', day: 'numeric'
    });
  }
}
