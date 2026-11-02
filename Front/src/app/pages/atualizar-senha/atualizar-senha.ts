import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Recuperação de senha, etapa 2: código recebido por e-mail + nova senha. */
@Component({
  selector: 'app-atualizar-senha',
  imports: [FormsModule, RouterLink],
  templateUrl: './atualizar-senha.html',
  styleUrl: '../login/login.css',
})
export class AtualizarSenhaPage {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  // Vindos da etapa 1 (navigation state), quando o usuário chega por lá
  private readonly estado = this.router.currentNavigation()?.extras.state;
  protected cpf: string = this.estado?.['cpf'] ?? '';
  protected readonly info = signal<string | null>(this.estado?.['mensagem'] ?? null);

  protected codigo = '';
  protected novaSenha = '';
  protected confirmacao = '';
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);

  protected handleSubmit(): void {
    this.info.set(null);

    // Conferência rápida antes de chamar a API (a procedure também valida)
    if (this.novaSenha !== this.confirmacao) {
      this.error.set('A confirmação não confere com a nova senha');
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    this.authService
      .atualizarSenha({
        cpf: this.cpf,
        codigo: this.codigo.trim(),
        novaSenha: this.novaSenha,
        confirmacao: this.confirmacao,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/login'], {
            state: { mensagem: 'Senha atualizada com sucesso. Entre com a nova senha.' },
          });
        },
        error: (err) => {
          this.error.set(mensagemDeErro(err));
          this.loading.set(false);
        },
      });
  }
}
