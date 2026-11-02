import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink],
  templateUrl: './navbar.html',
  styleUrl: './navbar.css',
})
export class Navbar {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly menuAberto = signal(false);

  protected sair(): void {
    // Volta ao login mesmo se o registro do logout falhar (a sessão local é limpa de qualquer forma)
    this.authService
      .logout()
      .pipe(finalize(() => this.router.navigate(['/login'])))
      .subscribe({ error: (err) => console.error('Erro ao registrar logout:', err) });
  }
}
