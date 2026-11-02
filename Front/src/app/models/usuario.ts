export interface UsuarioLogado {
  idUsuario: number;
  nome: string;
  email: string;
}

/** Retorno do POST /Auth/login: dados do usuário + token JWT da sessão. */
export interface Sessao extends UsuarioLogado {
  token: string;
  expiraEm: string;
}
