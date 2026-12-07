/** Situação financeira do paciente (valores aceitos pelo banco). */
export type StatusPagamento = 'Adimplente' | 'Inadimplente';

/** Confirmação do agendamento pelo paciente (link do lembrete de WhatsApp). Só o paciente muda o valor. */
export type ConfirmacaoConsulta = 'confirmacaoPendente' | 'confirmado';

/** Resposta de POST /Consulta/confirmar (página pública de confirmação). */
export interface ResultadoConfirmacao {
  paciente: string;
  dataConsulta: string;
  nomeProfissional: string;
  jaConfirmada: boolean;
}

export interface Paciente {
  idPaciente?: number;
  nome: string;
  telefone: string;
  cpf: string;
  cep?: string | null;
  /** Preenchido pela consulta do CEP (GET /Cep/{cep}); só leitura no formulário. */
  logradouro?: string | null;
  /** Digitado pelo usuário (o ViaCEP não informa o número). */
  numero?: string | null;
  /** Preenchido pela consulta do CEP (GET /Cep/{cep}); só leitura no formulário. */
  bairro?: string | null;
  statusPagamento: StatusPagamento;
  fkIdUsuario?: number;
}

export interface Consulta {
  idConsulta?: number;
  dataConsulta: string;
  duracaoMinutos: number;
  /** true = com desconto. */
  categoria: boolean;
  valorConsulta: number;
  valorDesconto: number;
  /** Quanto a consulta custa para o profissional (despesa). Obrigatório; null = ainda não preenchido. */
  custoConsulta: number | null;
  /** Calculado pelo banco a partir da categoria; só leitura (não é enviado à API). */
  valorFinalConsulta?: number | null;
  /** Dia do mês do vencimento (1 a 30). */
  diaVencimento: number;
  /** Vem da API (só leitura): o paciente confirma pelo link do lembrete; não é enviado no cadastro/edição. */
  confirmacaoConsulta?: ConfirmacaoConsulta;
  fkIdUsuario?: number;
}

/** Item retornado por GET /Consulta/GetTableData (tabela de pacientes). */
export interface PacienteLinha {
  idConsulta: number;
  idPaciente: number;
  nome: string;
  telefone: string;
  cpf: string;
  dataConsulta: string;
  statusPagamento: StatusPagamento;
  confirmacaoConsulta: ConfirmacaoConsulta;
}

/** Item retornado por GET /Consulta (dados completos da consulta e do paciente). */
export interface ConsultaDetalhe extends PacienteLinha {
  cep: string | null;
  logradouro: string | null;
  numero: string | null;
  bairro: string | null;
  duracaoMinutos: number;
  categoria: boolean;
  valorConsulta: number;
  valorDesconto: number;
  valorFinalConsulta: number | null;
  custoConsulta: number;
  diaVencimento: number;
}

/** Item retornado por POST /Consulta/FinancialAnalysis: data da consulta x receita (valor final − custo). */
export interface PontoReceita {
  data: string;
  receita: number;
}

/** Retorno de GET /Cep/{cep}: a API consulta o ViaCEP e devolve só estes campos. */
export interface Endereco {
  logradouro: string | null;
  bairro: string | null;
}

/** Objeto único usado pelo formulário de cadastro/edição. */
export type PacienteComConsulta = Paciente & Consulta;
