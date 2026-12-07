import { CurrencyPipe, DatePipe, NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { Observable, map } from 'rxjs';

import { Footer } from '../../components/footer/footer';
import { Modal } from '../../components/modal/modal';
import { Navbar } from '../../components/navbar/navbar';
import { PacienteForm } from '../../components/paciente-form/paciente-form';
import { GraficoReceita } from '../../components/grafico-receita/grafico-receita';
import {
  ConfirmacaoConsulta,
  PacienteComConsulta,
  PacienteLinha,
  PontoReceita,
} from '../../models/paciente';
import { ConsultaTempoRealService } from '../../services/consulta-tempo-real.service';
import { ConsultaService } from '../../services/consulta.service';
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

const digitos = (texto: string): string => texto.replace(/\D/g, '');

/**
 * Telefone: só dígitos, espaços, parênteses, hífen e "+", com DDD (10 ou 11 dígitos) ou com o
 * código do país 55 (12 ou 13 dígitos) — mesma regra que a API usa para enviar o lembrete no WhatsApp.
 */
const telefoneValido = (telefone: string): boolean => {
  if (!/^[\d\s()+-]+$/.test(telefone.trim())) return false;
  const n = digitos(telefone);
  return n.length === 10 || n.length === 11 || ((n.length === 12 || n.length === 13) && n.startsWith('55'));
};

/** CPF: 11 dígitos, com ou sem a máscara 000.000.000-00 (mesma regra da API). */
const cpfValido = (cpf: string): boolean =>
  /^[\d.\-\s]+$/.test(cpf.trim()) && digitos(cpf).length === 11;

/**
 * Mensagens dos campos preenchidos com valor inválido (letras no CPF/telefone, valores negativos...).
 * O CPF só é conferido no cadastro: na edição ele está bloqueado e não é enviado.
 */
const camposInvalidos = (p: PacienteComConsulta, conferirCpf: boolean): string[] => {
  const erros: string[] = [];
  const inteiro = (v: number) => Number.isInteger(Number(v));

  if (!telefoneValido(p.telefone)) {
    erros.push('Telefone para Contato deve ter apenas números, com DDD (ex.: (83) 99999-9999)');
  }
  if (conferirCpf && !cpfValido(p.cpf)) {
    erros.push('CPF deve ter 11 números (ex.: 000.000.000-00)');
  }
  if (!inteiro(p.duracaoMinutos) || p.duracaoMinutos <= 0) {
    erros.push('Duração (minutos) deve ser um número inteiro maior que zero');
  }
  if (p.valorConsulta < 0) erros.push('Valor da Consulta não pode ser negativo');
  if (p.categoria && (p.valorDesconto < 0 || p.valorDesconto > 100)) {
    erros.push('Desconto (%) deve estar entre 0 e 100');
  }
  if (p.custoConsulta !== null && p.custoConsulta < 0) erros.push('Custo por Consulta não pode ser negativo');
  if (!inteiro(p.diaVencimento) || p.diaVencimento < 1 || p.diaVencimento > 30) {
    erros.push('Dia do Vencimento deve ser um número inteiro de 1 a 30');
  }
  return erros;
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

/** Rótulo, ícone (Bootstrap Icons) e cor de cada situação da confirmação do agendamento. */
const OPCOES_CONFIRMACAO: Record<ConfirmacaoConsulta, { rotulo: string; icone: string; cor: string }> = {
  confirmacaoPendente: { rotulo: 'Pendente', icone: 'bi-hourglass-split', cor: 'text-warning' },
  confirmado: { rotulo: 'Confirmado', icone: 'bi-check-circle-fill', cor: 'text-success' },
};

/** Dia exibido no calendário (inclui os dias do mês anterior/seguinte que completam as semanas). */
interface DiaCalendario {
  data: Date;
  chave: string; // yyyy-MM-dd
  doMes: boolean;
  hoje: boolean;
  consultas: PacienteLinha[];
}

/** Flyout do dia aberto: posição fixa na tela (abaixo ou acima do dia, o que tiver mais espaço). */
interface FlyoutDia {
  chave: string;
  data: Date;
  top: number | null;
  bottom: number | null;
  left: number;
  largura: number;
  alturaMaxima: number;
}

/** Tempo para o mouse sair do dia e entrar no flyout (ou no menu de pagamento) sem que ele feche. */
const ATRASO_FECHAR_FLYOUT_MS = 250;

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
  // Fecha o flyout do dia ao clicar fora, apertar Esc, rolar ou redimensionar a janela
  host: {
    '(document:click)': 'aoClicarDocumento($event)',
    '(document:keydown.escape)': 'fecharFlyout()',
    '(window:resize)': 'fecharFlyout()',
    '(window:scroll)': 'fecharFlyout()',
  },
})
export class PacientePage implements OnInit {
  private readonly tempoReal = inject(ConsultaTempoRealService);
  private readonly consultaService = inject(ConsultaService);

  // ---------- Calendário ----------
  protected readonly diasSemana = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
  // Primeiro dia do mês exibido
  protected readonly mesAtual = signal(new Date(new Date().getFullYear(), new Date().getMonth(), 1));
  protected readonly tituloMes = computed(() => {
    const texto = this.mesAtual().toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });
    return texto.charAt(0).toUpperCase() + texto.slice(1);
  });
  // Consultas (já filtradas pela busca) agrupadas por dia (yyyy-MM-dd) e ordenadas por horário
  protected readonly consultasPorDia = computed(() => {
    const grupos = new Map<string, PacienteLinha[]>();
    for (const consulta of this.pacientesFiltrados()) {
      const data = new Date(consulta.dataConsulta);
      if (isNaN(data.getTime())) continue;
      const chave = paraIso(data);
      grupos.set(chave, [...(grupos.get(chave) ?? []), consulta]);
    }
    const horario = (c: PacienteLinha) => new Date(c.dataConsulta).getTime();
    grupos.forEach((lista) => lista.sort((a, b) => horario(a) - horario(b)));
    return grupos;
  });
  // Semanas completas (domingo a sábado) que cobrem o mês exibido: 5 ou 6 linhas
  protected readonly diasCalendario = computed<DiaCalendario[]>(() => {
    const inicioMes = this.mesAtual();
    const mes = inicioMes.getMonth();
    const ultimoDia = new Date(inicioMes.getFullYear(), mes + 1, 0);
    const totalDias = inicioMes.getDay() + ultimoDia.getDate();
    const semanas = Math.ceil(totalDias / 7);
    const hoje = paraIso(new Date());
    const porDia = this.consultasPorDia();

    return Array.from({ length: semanas * 7 }, (_, i) => {
      const data = new Date(inicioMes.getFullYear(), mes, 1 - inicioMes.getDay() + i);
      const chave = paraIso(data);
      return { data, chave, doMes: data.getMonth() === mes, hoje: chave === hoje, consultas: porDia.get(chave) ?? [] };
    });
  });
  protected readonly semanasDoMes = computed(() => this.diasCalendario().length / 7);
  // Flyout do dia: as linhas vêm do signal, então editar/excluir/mudar o pagamento atualiza o flyout aberto
  protected readonly flyout = signal<FlyoutDia | null>(null);
  protected readonly consultasDoFlyout = computed(() => {
    const aberto = this.flyout();
    return aberto ? (this.consultasPorDia().get(aberto.chave) ?? []) : [];
  });
  private timerFechamentoFlyout: ReturnType<typeof setTimeout> | undefined;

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

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.cancelarFechamentoFlyout();
      this.tempoReal.desconectar();
    });
  }

  ngOnInit(): void {
    this.fetchPacientes();

    // Tempo real (SignalR): quando o paciente confirma pelo link do WhatsApp, só a linha dele muda.
    // O calendário e o flyout aberto atualizam sozinhos (são computed da lista).
    this.tempoReal.conectar({
      confirmada: (idConsulta) => this.marcarConfirmada(idConsulta),
      reconectado: () => this.fetchPacientes(),
    });
  }

  /** Aplica a confirmação recebida em tempo real na lista e nos modais de Detalhes/Editar, se estiverem abertos. */
  private marcarConfirmada(idConsulta: number): void {
    const confirmado = 'confirmado' as const;
    this.pacientes.update((lista) =>
      lista.map((p) => (p.idConsulta === idConsulta ? { ...p, confirmacaoConsulta: confirmado } : p)),
    );
    // Só o campo de confirmação muda: o que o usuário já digitou no Editar é mantido
    for (const modal of [this.pacienteDetalhes, this.pacienteEditando]) {
      const aberto = modal();
      if (aberto?.idConsulta === idConsulta) modal.set({ ...aberto, confirmacaoConsulta: confirmado });
    }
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
    if (!this.validarFormulario(dados, true)) return;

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
    this.fecharFlyout(); // o modal abre por cima: o flyout do dia não fica aberto atrás dele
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
    this.fecharFlyout();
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
    if (!this.validarFormulario(paciente, false)) return;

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

  /** Rótulo, ícone e cor da confirmação, usados no flyout e nos modais de Detalhes e Editar. */
  protected opcaoConfirmacao(confirmacao: ConfirmacaoConsulta) {
    return OPCOES_CONFIRMACAO[confirmacao] ?? OPCOES_CONFIRMACAO.confirmacaoPendente;
  }

  // ---------- Calendário e flyout do dia ----------

  protected mudarMes(delta: number): void {
    this.fecharFlyout();
    const atual = this.mesAtual();
    this.mesAtual.set(new Date(atual.getFullYear(), atual.getMonth() + delta, 1));
  }

  protected irParaHoje(): void {
    this.fecharFlyout();
    const hoje = new Date();
    this.mesAtual.set(new Date(hoje.getFullYear(), hoje.getMonth(), 1));
  }

  /**
   * Abre o flyout com as consultas do dia, abaixo do dia (ou acima, se tiver mais espaço),
   * centralizado nele e sem passar das bordas da tela.
   */
  protected abrirFlyout(evento: Event, chave: string, data: Date): void {
    this.cancelarFechamentoFlyout();
    if (this.flyout()?.chave === chave) return;

    const dia = (evento.currentTarget as HTMLElement).getBoundingClientRect();
    const margem = 8;
    const largura = Math.min(1000, window.innerWidth - margem * 2);
    const left = Math.max(margem, Math.min(dia.left + dia.width / 2 - largura / 2, window.innerWidth - largura - margem));
    const espacoAbaixo = window.innerHeight - dia.bottom - margem;
    const espacoAcima = dia.top - margem;
    const abaixo = espacoAbaixo >= 280 || espacoAbaixo >= espacoAcima;

    this.flyout.set({
      chave,
      data,
      left,
      largura,
      top: abaixo ? dia.bottom + 4 : null,
      bottom: abaixo ? null : window.innerHeight - dia.top + 4,
      alturaMaxima: (abaixo ? espacoAbaixo : espacoAcima) - 4,
    });
  }

  /** Fecha o flyout com um pequeno atraso, dando tempo de o mouse chegar até ele. */
  protected agendarFechamentoFlyout(): void {
    this.cancelarFechamentoFlyout();
    this.timerFechamentoFlyout = setTimeout(() => this.fecharFlyout(), ATRASO_FECHAR_FLYOUT_MS);
  }

  protected cancelarFechamentoFlyout(): void {
    clearTimeout(this.timerFechamentoFlyout);
    this.timerFechamentoFlyout = undefined;
  }

  protected fecharFlyout(): void {
    this.cancelarFechamentoFlyout();
    if (this.flyout()) this.flyout.set(null);
  }

  /** Clique fora do flyout do dia: fecha o flyout. */
  protected aoClicarDocumento(evento: MouseEvent): void {
    const alvo = evento.target as Element | null;
    if (this.flyout() && !alvo?.closest('.flyout-dia')) this.fecharFlyout();
  }

  /**
   * Confere o formulário antes de chamar a API: mostra no alerta do modal os campos obrigatórios
   * que faltam ou os que têm valor inválido. true = pode enviar.
   */
  private validarFormulario(dados: PacienteComConsulta, conferirCpf: boolean): boolean {
    const faltando = camposFaltando(dados);
    if (faltando.length) {
      this.erro.set(`Preencha os campos obrigatórios: ${faltando.join(', ')}.`);
      return false;
    }
    const invalidos = camposInvalidos(dados, conferirCpf);
    if (invalidos.length) {
      this.erro.set(`Corrija os campos: ${invalidos.join('; ')}.`);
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
