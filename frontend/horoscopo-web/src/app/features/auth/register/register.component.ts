import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../../services/auth.service';

@Component({
  selector: 'app-register',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatProgressSpinnerModule
  ],
  template: `
    <div class="page-container">
      <mat-card class="card-centered">
        <mat-card-header>
          <mat-card-title>⭐ Horóscopo</mat-card-title>
          <mat-card-subtitle>Crear cuenta</mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="onSubmit()" class="form-fields">

            <!-- Username -->
            <mat-form-field class="full-width">
              <mat-label>Usuario</mat-label>
              <input matInput formControlName="username" autocomplete="username" />
              @if (form.controls.username.errors?.['required'] && form.controls.username.touched) {
                <mat-error>El usuario es requerido</mat-error>
              } @else if (form.controls.username.errors?.['minlength'] && form.controls.username.touched) {
                <mat-error>Mínimo 3 caracteres</mat-error>
              } @else if (form.controls.username.errors?.['maxlength'] && form.controls.username.touched) {
                <mat-error>Máximo 50 caracteres</mat-error>
              } @else if (form.controls.username.errors?.['pattern'] && form.controls.username.touched) {
                <mat-error>Solo letras, números y guión bajo</mat-error>
              } @else if (form.controls.username.errors?.['serverError']) {
                <mat-error>{{ form.controls.username.errors?.['serverError'] }}</mat-error>
              }
            </mat-form-field>

            <!-- Email -->
            <mat-form-field class="full-width">
              <mat-label>Email</mat-label>
              <input matInput type="email" formControlName="email" autocomplete="email" />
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

            <!-- Contraseña -->
            <mat-form-field class="full-width">
              <mat-label>Contraseña</mat-label>
              <input matInput type="password" formControlName="password" autocomplete="new-password" />
              @if (form.controls.password.errors?.['required'] && form.controls.password.touched) {
                <mat-error>La contraseña es requerida</mat-error>
              } @else if (form.controls.password.errors?.['minlength'] && form.controls.password.touched) {
                <mat-error>Mínimo 8 caracteres</mat-error>
              } @else if (form.controls.password.errors?.['serverError']) {
                <mat-error>{{ form.controls.password.errors?.['serverError'] }}</mat-error>
              }
            </mat-form-field>

            @if (generalError()) {
              <p class="error-message">{{ generalError() }}</p>
            }

            <button mat-flat-button class="full-width" type="submit" [disabled]="loading()">
              @if (loading()) {
                <mat-spinner diameter="20" />
              } @else {
                Registrarme
              }
            </button>
          </form>
        </mat-card-content>

        <mat-card-actions>
          <p>¿Ya tenés cuenta? <a routerLink="/auth/login">Ingresá</a></p>
        </mat-card-actions>
      </mat-card>
    </div>
  `,
  styles: [`
    .form-fields { display: flex; flex-direction: column; gap: 8px; padding-top: 16px; }
    mat-card-actions { padding: 16px; text-align: center; }
    mat-card-actions a { color: var(--mat-sys-primary); }
  `]
})
export class RegisterComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);

  readonly loading = signal(false);
  readonly generalError = signal('');

  readonly form = this.fb.group({
    username: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50), Validators.pattern(/^[a-zA-Z0-9_]+$/)]],
    email: ['', [Validators.required, Validators.email]],
    birthDate: [null as Date | null, Validators.required],
    password: ['', [Validators.required, Validators.minLength(8)]]
  });

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.generalError.set('');

    const raw = this.form.value;
    const birthDate = raw.birthDate ? this.toIsoDate(raw.birthDate as Date) : '';

    this.auth.register({
      username: raw.username!,
      email: raw.email!,
      birthDate,
      password: raw.password!
    }).subscribe({
      next: () => {
        this.auth.login({ email: raw.email!, password: raw.password! }).subscribe({
          next: () => this.router.navigate(['/dashboard']),
          error: () => this.router.navigate(['/auth/login'])
        });
      },
      error: (err) => {
        this.loading.set(false);
        const detail: string = err.error?.detail ?? err.error?.title ?? '';
        this.mapServerError(detail);
      }
    });
  }

  private mapServerError(detail: string): void {
    if (!detail) {
      this.generalError.set('Error al registrar. Intentá de nuevo.');
      return;
    }

    const d = detail.toLowerCase();

    if (d.includes('username') || d.includes('usuario')) {
      this.form.controls.username.setErrors({ serverError: detail });
      this.form.controls.username.markAsTouched();
    } else if (d.includes('email')) {
      this.form.controls.email.setErrors({ serverError: detail });
      this.form.controls.email.markAsTouched();
    } else if (d.includes('birth') || d.includes('date') || d.includes('age') || d.includes('13') || d.includes('years')) {
      this.form.controls.birthDate.setErrors({ serverError: detail });
      this.form.controls.birthDate.markAsTouched();
    } else if (d.includes('password') || d.includes('uppercase') || d.includes('digit') || d.includes('alphanumeric') || d.includes('characters')) {
      this.form.controls.password.setErrors({ serverError: detail });
      this.form.controls.password.markAsTouched();
    } else {
      this.generalError.set(detail);
    }
  }

  private toIsoDate(date: Date): string {
    const y = date.getFullYear();
    const m = String(date.getMonth() + 1).padStart(2, '0');
    const d = String(date.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
}
