import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { AuthService } from '../../services/auth.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Situação do link de convite aberto na tela. */
type EstadoConvite = 'verificando' | 'valido' | 'invalido';

/**
 * Cadastro de novo usuário (profissional autônomo da área da saúde), somente por convite.
 * A pessoa recebe por e-mail o link /cadastro?convite=TOKEN; sem um convite válido o formulário não aparece.
 */
@Component({
  selector: 'app-cadastro',
  imports: [FormsModule, RouterLink],
  templateUrl: './cadastro.html',
  styleUrl: '../login/login.css',
})
export class CadastroPage implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private convite = '';
  protected nome = '';
  protected cpf = '';
  protected telefone = '';
  protected email = '';
  protected senha = '';
  protected confirmacao = '';
  protected readonly estado = signal<EstadoConvite>('verificando');
  protected readonly error = signal<string | null>(null);
  protected readonly loading = signal(false);

  ngOnInit(): void {
    this.convite = this.route.snapshot.queryParamMap.get('convite') ?? '';

    if (!this.convite) {
      this.estado.set('invalido');
      this.error.set('O cadastro é feito apenas pelo link de convite enviado por e-mail.');
      return;
    }

    // Etapa 1: confere o convite e preenche o e-mail (que não pode ser trocado)
    this.authService.validarConvite(this.convite).subscribe({
      next: ({ email }) => {
        this.email = email;
        this.estado.set('valido');
      },
      error: (err) => {
        // 404 = convite inexistente, expirado ou já usado
        this.estado.set('invalido');
        this.error.set(mensagemDeErro(err));
      },
    });
  }

  protected handleSubmit(): void {
    // Conferências rápidas antes de chamar a API (a API também valida a senha)
    if (this.senha.length < 6) {
      this.error.set('A senha deve ter no mínimo 6 caracteres');
      return;
    }
    if (this.senha !== this.confirmacao) {
      this.error.set('A confirmação não confere com a senha');
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    // Etapa 2: cria a conta e o convite deixa de valer
    this.authService
      .cadastrar({
        convite: this.convite,
        nome: this.nome,
        cpf: this.cpf,
        telefone: this.telefone,
        senha: this.senha,
      })
      .subscribe({
        next: () => {
          this.loading.set(false);
          this.router.navigate(['/login'], {
            state: { mensagem: 'Cadastro realizado. Entre com seu CPF e senha.' },
          });
        },
        error: (err) => {
          // 400 = CPF/campos inválidos; 404 = convite expirou ou já foi usado; 409 = CPF já cadastrado
          this.error.set(mensagemDeErro(err));
          this.loading.set(false);
        },
      });
  }
}
