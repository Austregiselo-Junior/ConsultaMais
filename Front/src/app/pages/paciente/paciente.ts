import { CurrencyPipe, DatePipe, NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Observable, map } from 'rxjs';

import { Footer } from '../../components/footer/footer';
import { Modal } from '../../components/modal/modal';
import { Navbar } from '../../components/navbar/navbar';
import { PacienteForm } from '../../components/paciente-form/paciente-form';
import { GraficoReceita } from '../../components/grafico-receita/grafico-receita';
import {
  PacienteComConsulta,
  PacienteLinha,
  PontoReceita,
  StatusPagamento,
} from '../../models/paciente';
import { ConsultaService } from '../../services/consulta.service';
import { PacienteService } from '../../services/paciente.service';
import { formatarCpf } from '../../utils/formatar-cpf';
import { mensagemDeErro } from '../../utils/mensagem-erro';

const pacienteVazio = (): PacienteComConsulta => ({
  nome: '',
  telefone: '',
  cpf: '',
  cep: '',
  logradouro: '',
  numero: '',
  bairro: '',
  dataConsulta: '',
  duracaoMinutos: 50,
  categoria: false,
  statusPagamento: 'Adimplente',
  valorConsulta: 0,
  valorDesconto: 0,
  custoConsulta: null,
  diaVencimento: 10,
});

/** Vazio = string em branco, null/undefined ou número inválido (input number apagado). */
const vazio = (valor: unknown): boolean =>
  valor === null || valor === undefined || (typeof valor === 'string' && valor.trim() === '') ||
  (typeof valor === 'number' && isNaN(valor));

/** Rótulos dos campos obrigatórios que não foram preenchidos (mesmos rótulos do formulário). */
const camposFaltando = (p: PacienteComConsulta): string[] => {
  const obrigatorios: [string, unknown][] = [
    ['Nome do Paciente', p.nome],
    ['Telefone para Contato', p.telefone],
    ['CPF', p.cpf],
    ['Data e Hora da Consulta', p.dataConsulta],
    ['Duração (minutos)', p.duracaoMinutos],
    ['Valor da Consulta', p.valorConsulta],
    ['Custo por Consulta', p.custoConsulta],
    ['Dia do Vencimento', p.diaVencimento],
  ];
  if (p.categoria) obrigatorios.push(['Desconto (%)', p.valorDesconto]);
  return obrigatorios.filter(([, valor]) => vazio(valor)).map(([rotulo]) => rotulo);
};

/** Minúsculas e sem acentos, para a busca ignorar "Antônio" x "antonio". */
const normalizar = (texto: string): string =>
  texto.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');

/** Data ISO da consulta no formato exibido na tabela (dd/MM/yyyy). */
const formatarData = (data: string): string => {
  const d = new Date(data);
  if (isNaN(d.getTime())) return '';
  const dois = (n: number) => String(n).padStart(2, '0');
  return `${dois(d.getDate())}/${dois(d.getMonth() + 1)}/${d.getFullYear()}`;
};

/** Opções do flyout da coluna Pagamento (ícone do Bootstrap Icons + cor). */
const OPCOES_STATUS: { valor: StatusPagamento; icone: string; cor: string }[] = [
  { valor: 'Adimplente', icone: 'bi-check-circle-fill', cor: 'text-success' },
  { valor: 'Inadimplente', icone: 'bi-exclamation-triangle-fill', cor: 'text-danger' },
];

/** Flyout aberto: linha clicada e posição na tela (fixed, para não ser cortado pela rolagem da tabela). */
interface MenuStatus {
  linha: PacienteLinha;
  top: number;
  left: number;
}

/** Data no formato dd/MM/yyyy (ou dd/MM/yy); null se for inválida. */
const lerData = (texto: string): Date | null => {
  const partes = texto.trim().match(/^(\d{1,2})\/(\d{1,2})\/(\d{2}|\d{4})$/);
  if (!partes) return null;
  const [, dia, mes, ano] = partes.map(Number);
  const anoCompleto = ano < 100 ? 2000 + ano : ano;
  const data = new Date(anoCompleto, mes - 1, dia);
  // Rejeita datas que o JS "corrige", como 31/02 virando 03/03
  return data.getDate() === dia && data.getMonth() === mes - 1 ? data : null;
};

/**
 * Lê o filtro de datas da Análise Financeira: "01/12/2026 - 30/12/2026" ou uma única data.
 * Devolve as datas em yyyy-MM-dd (formato que a API espera). Vazio = sem filtro (null). Inválido = mensagem de erro.
 */
const lerPeriodo = (texto: string): { inicio: string; fim: string } | null | string => {
  const valor = texto.trim();
  if (!valor) return null;

  // Separador entre as datas: "-", "–", " a " ou " até " (as datas usam "/", então o hífen não conflita)
  const [textoInicio, textoFim = textoInicio, ...resto] = valor.split(/\s*[-–]\s*|\s+(?:a|até)\s+/i);
  const inicio = lerData(textoInicio);
  const fim = lerData(textoFim);
  if (resto.length || !inicio || !fim) {
    return 'Período inválido. Use o formato dd/mm/aaaa - dd/mm/aaaa (ex.: 01/12/2026 - 30/12/2026).';
  }
  if (inicio > fim) return 'A data inicial deve ser anterior ou igual à data final.';

  // A procedure já considera o dia final inteiro
  return { inicio: paraIso(inicio), fim: paraIso(fim) };
};

/** Date local → yyyy-MM-dd (sem toISOString, que converteria para UTC e poderia mudar o dia). */
const paraIso = (d: Date): string =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

@Component({
  selector: 'app-paciente',
  imports: [DatePipe, CurrencyPipe, NgTemplateOutlet, Navbar, Footer, Modal, PacienteForm, GraficoReceita],
  templateUrl: './paciente.html',
  styleUrl: '../../utils/GenericStyler.css',
  // Fecha o flyout de pagamento ao clicar fora, apertar Esc, rolar ou redimensionar a janela
  host: {
    '(document:click)': 'fecharMenuStatus()',
    '(document:keydown.escape)': 'fecharMenuStatus()',
    '(window:resize)': 'fecharMenuStatus()',
    '(window:scroll)': 'fecharMenuStatus()',
  },
})
export class PacientePage implements OnInit {
  private readonly pacienteService = inject(PacienteService);
  private readonly consultaService = inject(ConsultaService);

  protected readonly formatarCpf = formatarCpf;
  protected readonly pacientes = signal<PacienteLinha[]>([]);
  // Texto digitado na ferramenta de busca
  protected readonly busca = signal('');
  // Lista exibida na tabela: filtra por nome, telefone, CPF ou data da consulta (dd/MM/yyyy)
  protected readonly pacientesFiltrados = computed(() => {
    const termo = normalizar(this.busca().trim());
    if (!termo) return this.pacientes();
    return this.pacientes().filter((p) =>
      [p.nome, p.telefone, p.cpf, formatarData(p.dataConsulta)].some((campo) =>
        normalizar(campo ?? '').includes(termo),
      ),
    );
  });
  protected readonly showModalNovoPaciente = signal(false);
  protected readonly pacienteEditando = signal<PacienteComConsulta | null>(null);
  protected readonly pacienteDetalhes = signal<PacienteComConsulta | null>(null);
  // Análise Financeira: modal aberto, filtro de datas e pontos do gráfico
  protected readonly showAnaliseFinanceira = signal(false);
  protected readonly buscaPeriodo = signal('');
  protected readonly erroPeriodo = signal<string | null>(null);
  protected readonly pontosReceita = signal<PontoReceita[] | null>(null);
  protected readonly carregandoGrafico = signal(false);
  protected novoPaciente = pacienteVazio();
  // Checkbox "várias consultas do mesmo paciente": após adicionar, o modal continua aberto
  // com os dados do paciente preenchidos e só os campos da consulta são limpos
  protected readonly variasConsultas = signal(false);
  // Quantas consultas já foram adicionadas para o paciente atual (> 0 trava o CPF)
  protected readonly consultasAdicionadas = signal(0);
  protected readonly sucessoNovaConsulta = signal<string | null>(null);
  // Mensagem da API exibida no alerta (dentro do modal aberto ou no topo da página)
  protected readonly erro = signal<string | null>(null);
  // Flyout da coluna Pagamento
  protected readonly opcoesStatus = OPCOES_STATUS;
  protected readonly menuStatus = signal<MenuStatus | null>(null);
  // Paciente cujo status está sendo gravado (desabilita o botão enquanto isso)
  protected readonly salvandoStatus = signal<number | null>(null);

  ngOnInit(): void {
    this.fetchPacientes();
  }

  protected fetchPacientes(): void {
    this.consultaService.listarTabela().subscribe({
      next: (pacientes) => this.pacientes.set(pacientes),
      error: (err) => {
        console.error('Erro ao buscar pacientes:', err.message);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected abrirNovoPaciente(): void {
    this.erro.set(null);
    this.showModalNovoPaciente.set(true);
  }

  protected fecharNovoPaciente(): void {
    this.erro.set(null);
    this.showModalNovoPaciente.set(false);
    // Se já adicionou consultas no modo "mesmo paciente", o próximo cadastro começa do zero
    if (this.consultasAdicionadas() > 0) this.novoPaciente = pacienteVazio();
    this.consultasAdicionadas.set(0);
    this.sucessoNovaConsulta.set(null);
  }

  /** Liga/desliga o modo "várias consultas do mesmo paciente". Ao desligar, o CPF volta a ser editável. */
  protected alternarVariasConsultas(ativo: boolean): void {
    this.variasConsultas.set(ativo);
    if (!ativo) {
      this.consultasAdicionadas.set(0);
      this.sucessoNovaConsulta.set(null);
    }
  }

  /** Abre o modal já com o gráfico de todas as consultas (sem filtro de período). */
  protected abrirAnaliseFinanceira(): void {
    this.erro.set(null);
    this.showAnaliseFinanceira.set(true);
    this.gerarGrafico();
  }

  protected fecharAnaliseFinanceira(): void {
    this.showAnaliseFinanceira.set(false);
    this.buscaPeriodo.set('');
    this.erroPeriodo.set(null);
    this.pontosReceita.set(null);
  }

  /**
   * Envia só o período para POST /Consulta/FinancialAnalysis. A API busca no banco as consultas
   * do usuário nesse intervalo (em ordem cronológica) e devolve a receita de cada uma.
   */
  protected gerarGrafico(): void {
    const periodo = lerPeriodo(this.buscaPeriodo());
    if (typeof periodo === 'string') {
      this.erroPeriodo.set(periodo);
      return;
    }
    this.erroPeriodo.set(null);

    this.carregandoGrafico.set(true);
    this.consultaService.analiseFinanceira(periodo?.inicio ?? null, periodo?.fim ?? null).subscribe({
      next: (pontos) => {
        this.pontosReceita.set(pontos);
        this.carregandoGrafico.set(false);
      },
      error: (err) => {
        console.error('Erro ao gerar o gráfico:', err);
        this.erroPeriodo.set(mensagemDeErro(err));
        this.carregandoGrafico.set(false);
      },
    });
  }

  protected fecharEdicao(): void {
    this.erro.set(null);
    this.pacienteEditando.set(null);
  }

  protected limparNovoPaciente(): void {
    this.novoPaciente = pacienteVazio();
    this.consultasAdicionadas.set(0);
    this.sucessoNovaConsulta.set(null);
  }

  protected handleAddPaciente(): void {
    const dados = this.novoPaciente;
    this.erro.set(null);
    this.sucessoNovaConsulta.set(null);
    if (!this.validarObrigatorios(dados)) return;

    // Uma única chamada (POST /Consulta): a procedure InsertConsultation cria o paciente (ou reaproveita
    // o já cadastrado com o mesmo CPF) e a consulta na mesma transação. O CPF é único no sistema:
    // se já for paciente de outro profissional, a API responde 409 e a mensagem aparece no formulário.
    // O usuário dono dos dois registros vem do token da sessão.
    this.consultaService.adicionar(dados).subscribe({
      next: (resposta) => {
        console.log('Consulta adicionada:', resposta);
        this.fetchPacientes();

        if (!this.variasConsultas()) {
          this.showModalNovoPaciente.set(false);
          this.novoPaciente = pacienteVazio();
          return;
        }

        // Mesmo paciente: mantém o modal aberto e todos os campos preenchidos, limpando só a data e hora
        const nome = dados.nome;
        this.novoPaciente = { ...dados, dataConsulta: '' };
        this.consultasAdicionadas.update((n) => n + 1);
        const quando = new Date(dados.dataConsulta).toLocaleString('pt-BR', {
          dateStyle: 'short',
          timeStyle: 'short',
        });
        this.sucessoNovaConsulta.set(
          `Consulta de ${quando} adicionada (${this.consultasAdicionadas()} para ${nome}). ` +
            'Informe a data e hora da próxima consulta.',
        );
      },
      error: (err) => {
        console.error('Erro ao adicionar paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleDetalhesClick(linha: PacienteLinha): void {
    this.erro.set(null);
    this.carregarCompleto(linha).subscribe({
      next: (paciente) => this.pacienteDetalhes.set(paciente),
      error: (err) => {
        console.error('Erro ao carregar detalhes:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleEditClick(linha: PacienteLinha): void {
    this.erro.set(null);
    this.carregarCompleto(linha).subscribe({
      // datetime-local só aceita yyyy-MM-ddTHH:mm. O CPF aparece formatado no campo bloqueado
      // (a edição não envia o CPF para a API, então a máscara não chega ao banco)
      next: (paciente) =>
        this.pacienteEditando.set({
          ...paciente,
          cpf: formatarCpf(paciente.cpf),
          dataConsulta: paciente.dataConsulta?.slice(0, 16) ?? '',
        }),
      error: (err) => {
        console.error('Erro ao carregar paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleEditPaciente(): void {
    const paciente = this.pacienteEditando();
    if (!paciente?.idPaciente || !paciente.idConsulta) return;
    this.erro.set(null);
    if (!this.validarObrigatorios(paciente)) return;

    // Uma única chamada (PUT /Consulta/{id}): a procedure UpdateConsultationById atualiza o paciente
    // e a consulta na mesma transação. Se a consulta for recusada, o paciente também não é alterado.
    this.consultaService.atualizar(paciente.idConsulta, paciente).subscribe({
      next: (resposta) => {
        console.log('Paciente atualizado:', resposta);
        this.pacienteEditando.set(null);
        this.fetchPacientes();
      },
      error: (err) => {
        console.error('Erro ao atualizar paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleDeletePaciente(linha: PacienteLinha): void {
    this.erro.set(null);

    // Cada linha é uma consulta: exclui só ela (o paciente pode ter outras consultas)
    this.consultaService.remover(linha.idConsulta).subscribe({
      next: () => {
        console.log('Consulta excluída:', linha.idConsulta);
        this.fetchPacientes();
      },
      error: (err) => {
        console.error('Erro ao excluir consulta:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  /** Ícone e cor de um status, usados no botão da coluna e no flyout. */
  protected opcaoStatus(status: StatusPagamento) {
    return OPCOES_STATUS.find((o) => o.valor === status) ?? OPCOES_STATUS[0];
  }

  /** Abre o flyout logo abaixo do botão clicado (ou fecha, se já estiver aberto nessa linha). */
  protected abrirMenuStatus(evento: MouseEvent, linha: PacienteLinha): void {
    evento.stopPropagation(); // não deixa o document:click fechar o menu na mesma hora
    if (this.menuStatus()?.linha.idConsulta === linha.idConsulta) {
      this.fecharMenuStatus();
      return;
    }
    const botao = (evento.currentTarget as HTMLElement).getBoundingClientRect();
    // No celular o botão fica encostado na direita: alinha o menu para não passar da borda da tela
    const larguraMenu = 200; // min-width do .menu-status (12rem) + margem
    const left = Math.max(8, Math.min(botao.left, window.innerWidth - larguraMenu - 8));
    this.menuStatus.set({ linha, top: botao.bottom + 4, left });
  }

  protected fecharMenuStatus(): void {
    if (this.menuStatus()) this.menuStatus.set(null);
  }

  /** Grava a nova situação (PATCH /Paciente/{id}/StatusPagamento) e mostra o valor devolvido pelo banco. */
  protected alterarStatus(linha: PacienteLinha, status: StatusPagamento): void {
    this.fecharMenuStatus();
    if (linha.statusPagamento === status) return;
    this.erro.set(null);
    this.salvandoStatus.set(linha.idPaciente);

    this.pacienteService.alterarStatusPagamento(linha.idPaciente, status === 'Adimplente').subscribe({
      next: ({ statusPagamento }) => {
        // O status é do paciente: atualiza todas as linhas (consultas) dele
        this.pacientes.update((lista) =>
          lista.map((p) => (p.idPaciente === linha.idPaciente ? { ...p, statusPagamento } : p)),
        );
        this.salvandoStatus.set(null);
      },
      error: (err) => {
        console.error('Erro ao alterar a situação do pagamento:', err);
        this.erro.set(mensagemDeErro(err));
        this.salvandoStatus.set(null);
      },
    });
  }

  /** Mostra no alerta do modal quais campos obrigatórios faltam; true = tudo preenchido. */
  private validarObrigatorios(dados: PacienteComConsulta): boolean {
    const faltando = camposFaltando(dados);
    if (faltando.length) {
      this.erro.set(`Preencha os campos obrigatórios: ${faltando.join(', ')}.`);
      return false;
    }
    return true;
  }

  /** Busca em GET /Consulta os dados completos (paciente + consulta) da linha clicada. */
  private carregarCompleto(linha: PacienteLinha): Observable<PacienteComConsulta> {
    return this.consultaService.listarDetalhes().pipe(
      map((consultas) => {
        const consulta = consultas.find((c) => c.idConsulta === linha.idConsulta);
        if (!consulta) {
          throw new HttpErrorResponse({ status: 404, error: { message: 'Consulta não encontrada.' } });
        }
        return {
          ...pacienteVazio(),
          ...consulta,
          cep: consulta.cep ?? '',
          logradouro: consulta.logradouro ?? '',
          numero: consulta.numero ?? '',
          bairro: consulta.bairro ?? '',
        };
      }),
    );
  }
}
