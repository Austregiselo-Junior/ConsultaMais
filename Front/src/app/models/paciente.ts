/** Situação financeira do paciente (valores aceitos pelo banco). */
export type StatusPagamento = 'Regular' | 'Inadimplente';

export interface Paciente {
  idPaciente?: number;
  nome: string;
  telefone: string;
  cpf: string;
  cep?: string | null;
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
  valorPago: number;
  /** Dia do mês do vencimento (1 a 30). */
  diaVencimento: number;
  fkIdUsuario?: number;
  fkIdPaciente?: number;
}

/** Item retornado por GET /Paciente/TabelaSimples. */
export interface PacienteLinha {
  idConsulta: number;
  idPaciente: number;
  nome: string;
  telefone: string;
  cpf: string;
  dataConsulta: string;
  statusPagamento: StatusPagamento;
}

/** Objeto único usado pelo formulário de cadastro/edição. */
export type PacienteComConsulta = Paciente & Consulta;
