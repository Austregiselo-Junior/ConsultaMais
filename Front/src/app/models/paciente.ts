export interface Paciente {
  idPaciente?: number;
  nome: string;
  telefone: string;
  cpf: string;
  fkIdUsuario?: number;
}

export interface Consulta {
  idConsulta?: number;
  dataConsulta: string;
  duracaoMinutos: number;
  categoria: 'ComDesconto' | 'SemDesconto';
  statusPagamento: 'Pago' | 'Pendente';
  valorConsulta: number;
  valorPago: number;
  vencimento: string;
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
}

/** Objeto único usado pelo formulário de cadastro/edição. */
export type PacienteComConsulta = Paciente & Consulta;
