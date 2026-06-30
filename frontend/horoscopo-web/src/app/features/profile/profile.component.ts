import { Component, inject, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { HoroscopeService } from '../../services/horoscope.service';
import { AuthService } from '../../services/auth.service';
import { zodiacEmoji } from '../../models/zodiac.helpers';
import type { UserDto } from '../../models/api.models';

const currentPasswordRequiredWhenNewPassword: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const newPassword = group.get('newPassword')?.value;
  const currentPassword = group.get('currentPassword')?.value;
  if (newPassword && !currentPassword) {
    return { currentPasswordRequired: true };
  }
  return null;
};

@Component({
  selector: 'app-profile',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatProgressSpinnerModule,
    MatToolbarModule,
    MatIconModule,
    MatDividerModule
  ],
  template: `
    <mat-toolbar color="primary">
      <button mat-icon-button routerLink="/dashboard">
        <mat-icon>arrow_back</mat-icon>
      </button>
      <span>Mi perfil</span>
    </mat-toolbar>

    <div class="page-container">
      <mat-card class="card-centered" style="max-width:520px">
        @if (pageLoading()) {
          <mat-card-content style="text-align:center;padding:40px">
            <mat-spinner style="margin:0 auto" />
          </mat-card-content>
        } @else {
          <mat-card-header>
            <mat-card-title>{{ profile()?.username }}</mat-card-title>
            <mat-card-subtitle>
              {{ emoji(profile()?.zodiacSign ?? '') }} {{ profile()?.zodiacSign }}
              &nbsp;·&nbsp;
              {{ formatBirthDate(profile()?.birthDate) }}
            </mat-card-subtitle>
          </mat-card-header>

          <mat-card-content>
            <div class="username-row">
              <span class="username-label">Usuario:</span>
              <span class="username-chip">{{ profile()?.username }}</span>
              <span class="muted-hint">(no se puede cambiar)</span>
            </div>

            <mat-divider style="margin: 16px 0" />

            <form [formGroup]="form" (ngSubmit)="onSubmit()" class="form-fields">

              <!-- Email -->
              <mat-form-field class="full-width">
                <mat-label>Email</mat-label>
                <input matInput type="email" formControlName="email" />
                @if (form.controls.email.errors?.['required'] && form.controls.email.touched) {
                  <mat-error>El email es requerido</mat-error>
                } @else if (form.controls.email.errors?.['email'] && form.controls.email.touched) {
                  <mat-error>Email inválido</mat-error>
                } @else if (form.controls.email.errors?.['serverError']) {
                  <mat-error>{{ form.controls.email.errors?.['serverError'] }}</mat-error>
                }
              </mat-form-field>

              <!-- Fecha de nacimiento -->
              <mat-form-field class="full-width">
                <mat-label>Fecha de nacimiento</mat-label>
                <input matInput [matDatepicker]="picker" formControlName="birthDate" />
                <mat-datepicker-toggle matIconSuffix [for]="picker" />
                <mat-datepicker #picker startView="multi-year" />
                @if (form.controls.birthDate.errors?.['required'] && form.controls.birthDate.touched) {
                  <mat-error>La fecha de nacimiento es requerida</mat-error>
                } @else if (form.controls.birthDate.errors?.['serverError']) {
                  <mat-error>{{ form.controls.birthDate.errors?.['serverError'] }}</mat-error>
                }
              </mat-form-field>

              <mat-divider style="margin: 8px 0" />
              <p class="section-label">Cambiar contraseña (opcional)</p>

              <!-- Contraseña actual -->
              <mat-form-field class="full-width">
                <mat-label>Contraseña actual</mat-label>
                <input matInput type="password" formControlName="currentPassword" autocomplete="current-password" />
                @if (form.errors?.['currentPasswordRequired'] && form.controls.newPassword.touched) {
                  <mat-error>Requerida para cambiar la contraseña</mat-error>
                } @else if (form.controls.currentPassword.errors?.['serverError']) {
                  <mat-error>{{ form.controls.currentPassword.errors?.['serverError'] }}</mat-error>
                }
              </mat-form-field>

              <!-- Nueva contraseña -->
              <mat-form-field class="full-width">
                <mat-label>Nueva contraseña</mat-label>
                <input matInput type="password" formControlName="newPassword" autocomplete="new-password" />
                @if (form.controls.newPassword.errors?.['minlength'] && form.controls.newPassword.touched) {
                  <mat-error>Mínimo 8 caracteres</mat-error>
                } @else if (form.controls.newPassword.errors?.['serverError']) {
                  <mat-error>{{ form.controls.newPassword.errors?.['serverError'] }}</mat-error>
                }
              </mat-form-field>

              @if (errorMessage()) {
                <p class="error-message">{{ errorMessage() }}</p>
              }
              @if (successMessage()) {
                <p class="success-message">{{ successMessage() }}</p>
              }

              <button mat-flat-button class="full-width" type="submit" [disabled]="saving()">
                @if (saving()) {
                  <mat-spinner diameter="20" />
                } @else {
                  Guardar cambios
                }
              </button>
            </form>
          </mat-card-content>
        }
      </mat-card>
    </div>
  `,
  styles: [`
    .form-fields { display: flex; flex-direction: column; gap: 8px; padding-top: 8px; }
    .username-row { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
    .username-label { font-weight: 500; }
    .username-chip {
      background: var(--mat-sys-surface-variant);
      padding: 4px 12px;
      border-radius: 16px;
      font-family: monospace;
    }
    .muted-hint { color: var(--mat-sys-on-surface-variant); font-size: 0.8rem; }
    .section-label { color: var(--mat-sys-on-surface-variant); font-size: 0.85rem; margin: 0; }
    .success-message { color: var(--mat-sys-tertiary); font-size: 0.85rem; margin: 4px 0 0; }
  `]
})
export class ProfileComponent implements OnInit {
  private readonly horoscopeService = inject(HoroscopeService);
  private readonly authService = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  readonly profile = signal<UserDto | null>(null);
  readonly pageLoading = signal(true);
  readonly saving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');

  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    birthDate: [null as Date | null, Validators.required],
    currentPassword: [''],
    newPassword: ['', [Validators.minLength(8)]]
  }, { validators: currentPasswordRequiredWhenNewPassword });

  ngOnInit(): void {
    this.horoscopeService.getProfile().subscribe({
      next: (user) => {
        this.profile.set(user);
        this.form.patchValue({
          email: user.email,
          birthDate: new Date(user.birthDate + 'T12:00:00')
        });
        this.pageLoading.set(false);
      },
      error: () => this.pageLoading.set(false)
    });
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const raw = this.form.value;
    const birthDate = raw.birthDate ? this.toIsoDate(raw.birthDate as Date) : '';

    this.horoscopeService.updateProfile({
      email: raw.email!,
      birthDate,
      currentPassword: raw.currentPassword || undefined,
      newPassword: raw.newPassword || undefined
    }).subscribe({
      next: (user) => {
        this.profile.set(user);
        this.authService.updateCurrentUser(user);
        this.saving.set(false);
        this.successMessage.set('Perfil actualizado correctamente.');
        this.form.patchValue({ currentPassword: '', newPassword: '' });
      },
      error: (err) => {
        this.saving.set(false);
        const detail: string = err.error?.detail ?? '';
        this.mapServerError(detail);
      }
    });
  }

  emoji(sign: string): string {
    return zodiacEmoji(sign);
  }

  formatBirthDate(birthDate: string | undefined): string {
    if (!birthDate) return '';
    return new Date(birthDate + 'T12:00:00').toLocaleDateString('es-AR', {
      day: 'numeric', month: 'long', year: 'numeric'
    });
  }

  private mapServerError(detail: string): void {
    if (!detail) { this.errorMessage.set('Error al guardar los cambios.'); return; }
    const d = detail.toLowerCase();

    if (d.includes('email')) {
      this.form.controls.email.setErrors({ serverError: detail });
      this.form.controls.email.markAsTouched();
    } else if (d.includes('birth') || d.includes('date') || d.includes('age') || d.includes('13') || d.includes('years')) {
      this.form.controls.birthDate.setErrors({ serverError: detail });
      this.form.controls.birthDate.markAsTouched();
    } else if (d.includes('current password') || d.includes('incorrect')) {
      this.form.controls.currentPassword.setErrors({ serverError: detail });
      this.form.controls.currentPassword.markAsTouched();
    } else if (d.includes('password') || d.includes('uppercase') || d.includes('digit') || d.includes('alphanumeric')) {
      this.form.controls.newPassword.setErrors({ serverError: detail });
      this.form.controls.newPassword.markAsTouched();
    } else {
      this.errorMessage.set(detail);
    }
  }

  private toIsoDate(date: Date): string {
    const y = date.getFullYear();
    const m = String(date.getMonth() + 1).padStart(2, '0');
    const d = String(date.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
}
