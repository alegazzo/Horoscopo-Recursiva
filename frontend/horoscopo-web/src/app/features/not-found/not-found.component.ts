import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink, MatButtonModule],
  template: `
    <div class="page-container" style="flex-direction:column;gap:24px;text-align:center">
      <h1 style="font-size:5rem;margin:0">🌌</h1>
      <h2 style="margin:0">404 — Página no encontrada</h2>
      <p style="color:var(--mat-sys-on-surface-variant)">
        Las estrellas no pudieron encontrar lo que buscás.
      </p>
      <button mat-flat-button routerLink="/dashboard">Volver al dashboard</button>
    </div>
  `
})
export class NotFoundComponent {}
