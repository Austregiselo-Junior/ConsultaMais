import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Cadastro de novo usuário (fisioterapeuta). */
@Component({
  selector: 'app-cadastro',
  imports: [FormsModule, RouterLink],
  templateUrl: './cadastro.html',
  styleUrl: '../login/login.css',
})
export class CadastroPage {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected nome = '';
  protected cpf = '';
  protected telefone = '';
  protected email = '';
  protected valorConsulta: number | null = null;
  protected senha = '';
  protected confirmacao = '';
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);

  protected handleSubmit(): void {
    // Conferências rápidas antes de chamar a API (a API também valida a senha)
    if (this.senha.length < 6) {
      this.error.set('A senha deve ter no mínimo 6 caracteres');
      return;
    }
    if (this.valorConsulta === null || this.valorConsulta < 0) {
      this.error.set('Informe o valor da consulta');
      return;
    }
    if (this.senha !== this.confirmacao) {
      this.error.set('A confirmação não confere com a senha');
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    this.authService
      .cadastrar({
        nome: this.nome,
        cpf: this.cpf,
        telefone: this.telefone,
        email: this.email,
        senha: this.senha,
        valorConsulta: this.valorConsulta,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/login'], {
            state: { mensagem: 'Cadastro realizado. Entre com seu CPF e senha.' },
          });
        },
        error: (err) => {
          // 400 = CPF/campos inválidos; 409 = CPF ou e-mail já cadastrado
          this.error.set(mensagemDeErro(err));
          this.loading.set(false);
        },
      });
  }
}
