import { HttpErrorResponse } from '@angular/common/http';
import { Component, Input, OnChanges, OnDestroy, SimpleChanges, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';

import { PacienteComConsulta } from '../../models/paciente';
import { CepService } from '../../services/cep.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Só os dígitos do CEP ("01001-000" → "01001000"). */
const digitosCep = (cep: string | null | undefined): string => (cep ?? '').replace(/\D/g, '');

/** Campos do paciente e da consulta usados nos modais de cadastro e de edição. */
@Component({
  selector: 'app-paciente-form',
  imports: [FormsModule],
  templateUrl: './paciente-form.html',
})
export class PacienteForm implements OnChanges, OnDestroy {
  private readonly cepService = inject(CepService);

  @Input({ required: true }) paciente!: PacienteComConsulta;
  @Input() prefixo = '';
  /** Na edição o CPF não pode ser alterado (PUT /Consulta não recebe o CPF). */
  @Input() edicao = false;
  /** No cadastro de várias consultas do mesmo paciente, o CPF fica travado depois da primeira. */
  @Input() cpfTravado = false;

  protected readonly buscandoCep = signal(false);
  protected readonly erroCep = signal<string | null>(null);

  /** Último CEP (8 dígitos) consultado, para não chamar a API de novo com o mesmo valor. */
  private ultimoCepBuscado = '';
  /** Busca em andamento: cancelada se o usuário mudar o CEP antes da resposta chegar. */
  private buscaCep?: Subscription;

  ngOnChanges(changes: SimpleChanges): void {
    // Paciente novo no formulário (modal aberto, "Limpar", edição de outra consulta):
    // o endereço dele já veio junto (do banco ou vazio), então não precisa buscar o CEP de novo
    if (changes['paciente']) {
      this.buscaCep?.unsubscribe();
      this.buscandoCep.set(false);
      this.erroCep.set(null);
      this.ultimoCepBuscado = digitosCep(this.paciente.cep);
    }
  }

  ngOnDestroy(): void {
    this.buscaCep?.unsubscribe();
  }

  /** CPF: aceita só dígitos e a máscara (".", "-"); letras e outros caracteres são descartados ao digitar/colar. */
  protected aoDigitarCpf(evento: Event): void {
    this.paciente.cpf = this.filtrar(evento, /[^\d.-]/g);
  }

  /** Telefone: aceita só dígitos, espaço, parênteses, hífen e "+". */
  protected aoDigitarTelefone(evento: Event): void {
    this.paciente.telefone = this.filtrar(evento, /[^\d\s()+-]/g);
  }

  /** Campos numéricos que não podem ser negativos: bloqueia "-", "+" e a notação científica ("e"). */
  protected bloquearSinal(evento: KeyboardEvent): void {
    if (['-', '+', 'e', 'E'].includes(evento.key)) evento.preventDefault();
  }

  /** Remove do campo os caracteres não permitidos e devolve o valor limpo. */
  private filtrar(evento: Event, naoPermitidos: RegExp): string {
    const campo = evento.target as HTMLInputElement;
    const limpo = campo.value.replace(naoPermitidos, '');
    if (limpo !== campo.value) campo.value = limpo;
    return limpo;
  }

  /** Chamado a cada alteração do campo CEP: com 8 dígitos, busca logradouro e bairro na API. */
  protected aoMudarCep(valor: string): void {
    this.paciente.cep = valor;
    const cep = digitosCep(valor);

    if (cep.length !== 8) {
      // CEP incompleto ou apagado: o endereço anterior não vale mais
      this.buscaCep?.unsubscribe();
      this.buscandoCep.set(false);
      this.erroCep.set(null);
      this.ultimoCepBuscado = '';
      this.paciente.logradouro = '';
      this.paciente.bairro = '';
      return;
    }

    // Mostra o CEP com máscara (00000-000), seja qual for a forma digitada/colada
    this.paciente.cep = `${cep.slice(0, 5)}-${cep.slice(5)}`;
    if (cep === this.ultimoCepBuscado) return;

    this.ultimoCepBuscado = cep;
    this.buscaCep?.unsubscribe();
    this.buscandoCep.set(true);
    this.erroCep.set(null);

    this.buscaCep = this.cepService.buscar(cep).subscribe({
      next: (endereco) => {
        this.paciente.logradouro = endereco.logradouro ?? '';
        this.paciente.bairro = endereco.bairro ?? '';
        this.buscandoCep.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.paciente.logradouro = '';
        this.paciente.bairro = '';
        this.erroCep.set(mensagemDeErro(err));
        this.buscandoCep.set(false);
        // Permite tentar o mesmo CEP de novo (ex.: ViaCEP estava fora do ar)
        this.ultimoCepBuscado = '';
      },
    });
  }
}
