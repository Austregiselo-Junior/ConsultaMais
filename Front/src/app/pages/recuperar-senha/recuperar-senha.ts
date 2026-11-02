import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Recuperação de senha, etapa 1: pede CPF + e-mail e solicita o envio do código. */
@Component({
  selector: 'app-recuperar-senha',
  imports: [FormsModule, RouterLink],
  templateUrl: './recuperar-senha.html',
  styleUrl: '../login/login.css',
})
export class RecuperarSenhaPage {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected cpf = '';
  protected email = '';
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);

  protected handleSubmit(): void {
    this.loading.set(true);
    this.error.set(null);

    this.authService.recuperarSenha(this.cpf, this.email).subscribe({
      next: (resposta) => {
        this.loading.set(false);
        // Leva o CPF para a próxima etapa sem expô-lo na URL
        this.router.navigate(['/atualizar-senha'], {
          state: { cpf: this.cpf, mensagem: resposta.message },
        });
      },
      error: (err) => {
        this.error.set(mensagemDeErro(err));
        this.loading.set(false);
      },
    });
  }
}
