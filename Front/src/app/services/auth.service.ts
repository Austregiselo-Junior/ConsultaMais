import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, finalize, of, tap } from 'rxjs';

import { API_URL } from '../api.config';
import { Sessao } from '../models/usuario';

const CHAVE_SESSAO = 'sessao';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Auth`;

  /** Sessão salva no login, ou null se não houver uma válida. */
  get sessao(): Sessao | null {
    const salva = localStorage.getItem(CHAVE_SESSAO);
    if (!salva) return null;

    const sessao: Sessao = JSON.parse(salva);
    if (new Date(sessao.expiraEm) <= new Date()) {
      this.limparSessao();
      return null;
    }
    return sessao;
  }

  get token(): string | null {
    return this.sessao?.token ?? null;
  }

  get estaLogado(): boolean {
    return this.sessao !== null;
  }

  login(cpf: string, senha: string): Observable<Sessao> {
    return this.http
      .post<Sessao>(`${this.baseUrl}/login`, { cpf, senha })
      .pipe(tap((sessao) => localStorage.setItem(CHAVE_SESSAO, JSON.stringify(sessao))));
  }

  /** Cadastro por convite, etapa 1: confere o token do link e devolve o e-mail do convite. */
  validarConvite(convite: string): Observable<{ email: string }> {
    return this.http.post<{ email: string }>(`${API_URL}/Usuario/convite/validar`, { convite });
  }

  /** Cadastro por convite, etapa 2: cria a conta (o e-mail é o do convite, por isso não é enviado). */
  cadastrar(dados: {
    convite: string;
    nome: string;
    cpf: string;
    telefone: string;
    senha: string;
  }): Observable<unknown> {
    return this.http.post(`${API_URL}/Usuario`, dados);
  }

  /** Recuperação de senha, etapa 1: a API envia um código de 6 dígitos para o e-mail. */
  recuperarSenha(cpf: string, email: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/recuperar-senha`, { cpf, email });
  }

  /** Recuperação de senha, etapa 2: troca a senha usando o código recebido por e-mail. */
  atualizarSenha(dados: {
    cpf: string;
    codigo: string;
    novaSenha: string;
    confirmacao: string;
  }): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.baseUrl}/atualizar-senha`, dados);
  }

  /** Revoga a sessão na API (o token vai pelo interceptor) e limpa a sessão local. */
  logout(): Observable<unknown> {
    if (!this.estaLogado) return of(null);

    return this.http.post(`${this.baseUrl}/logout`, null).pipe(finalize(() => this.limparSessao()));
  }

  limparSessao(): void {
    localStorage.removeItem(CHAVE_SESSAO);
  }
}
