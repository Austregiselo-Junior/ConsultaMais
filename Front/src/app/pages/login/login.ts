import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class LoginPage {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected cpf = '';
  protected password = '';
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);
  // Mensagem vinda da tela de nova senha (navigation state)
  protected readonly info = signal<string | null>(
    this.router.currentNavigation()?.extras.state?.['mensagem'] ?? null,
  );

  protected handleSubmit(): void {
    this.loading.set(true);
    this.error.set(null);
    this.info.set(null);

    this.authService.login(this.cpf, this.password).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/paciente']);
      },
      error: (err) => {
        console.error('Erro ao tentar fazer login:', err);
        this.error.set(mensagemDeErro(err));
        this.loading.set(false);
      },
    });
  }
}
