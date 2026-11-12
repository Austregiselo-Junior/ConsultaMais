import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';

import { Footer } from '../../components/footer/footer';
import { Grafic } from '../../components/grafic/grafic';
import { Navbar } from '../../components/navbar/navbar';
import { ConsultaService } from '../../services/consulta.service';
import { FinanceiroService } from '../../services/financeiro.service';
import { PacienteService } from '../../services/paciente.service';
import { converterValor } from '../../utils/converter-valor';
import { formatarCpf } from '../../utils/formatar-cpf';
import { mensagemDeErro } from '../../utils/mensagem-erro';

interface LinhaFinanceiro {
  idConsulta: number;
  nome: string;
  cpf: string;
  valorConsulta: number | null;
}

@Component({
  selector: 'app-financeiro',
  imports: [CurrencyPipe, FormsModule, Navbar, Footer, Grafic],
  templateUrl: './financeiro.html',
  styleUrl: '../../utils/GenericStyler.css',
})
export class FinanceiroPage implements OnInit {
  carregarDados() {
    throw new Error('Chamar Get na API.');
  }
  private readonly pacienteService = inject(PacienteService);
  private readonly consultaService = inject(ConsultaService);
  private readonly financeiroService = inject(FinanceiroService);

  protected readonly linhas = signal<LinhaFinanceiro[]>([]);
  protected readonly total = computed(() =>
    this.linhas().reduce((soma, linha) => soma + (linha.valorConsulta ?? 0), 0),
  );
  protected readonly erro = signal<string | null>(null);
  protected readonly mostrarAjuda = signal(false);
  protected readonly custoMensal = signal('');
  protected readonly custoValor = computed(() => converterValor(this.custoMensal()));
  protected readonly custoInvalido = signal(false);
  protected readonly receitaMensal = signal<number | null>(null);

  /** Chamado ao teclar Enter no campo de custo; o aviso some quando o usuário volta a digitar. */
  protected validarCusto(): void {
    this.custoInvalido.set(this.custoMensal().trim() !== '' && this.custoValor() === null);
  }

  protected calcular(): void {
    const custo = this.custoValor();
    if (custo === null) return;

    this.erro.set(null);
    this.financeiroService.calcularReceita(custo).subscribe({
      next: ({ receitaMensal }) => this.receitaMensal.set(receitaMensal),
      error: (err) => {
        console.error('Erro ao calcular a receita mensal:', err);
        this.receitaMensal.set(null);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  ngOnInit(): void {
    // Nome e CPF vêm da tabela de pacientes; o valor vem da consulta correspondente.
    forkJoin([this.pacienteService.listar(), this.consultaService.listar()]).subscribe({
      next: ([pacientes, consultas]) => {
        const valores = new Map(consultas.map((c) => [c.idConsulta, c.valorConsulta]));
        this.linhas.set(
          pacientes.map((p) => ({
            idConsulta: p.idConsulta,
            nome: p.nome,
            cpf: formatarCpf(p.cpf),
            valorConsulta: valores.get(p.idConsulta) ?? null,
          })),
        );
      },
      error: (err) => {
        console.error('Erro ao buscar dados financeiros:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }
}
