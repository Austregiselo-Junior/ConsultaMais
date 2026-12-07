import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';
import {
  ConsultaDetalhe,
  PacienteComConsulta,
  PacienteLinha,
  PontoReceita,
  ResultadoConfirmacao,
} from '../models/paciente';

@Injectable({ providedIn: 'root' })
export class ConsultaService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Consulta`;

  /** Tabela de pacientes: uma linha por consulta (GetDataTable). */
  listarTabela(): Observable<PacienteLinha[]> {
    return this.http.get<PacienteLinha[]>(`${this.baseUrl}/GetTableData`);
  }

  /** Dados completos de cada consulta e do paciente (GetDataTableDetails). */
  listarDetalhes(): Observable<ConsultaDetalhe[]> {
    return this.http.get<ConsultaDetalhe[]>(this.baseUrl);
  }

  /**
   * Receita (valor final − custo) de cada consulta do período, para o gráfico
   * (POST /Consulta/FinancialAnalysis). A API busca os valores no banco; aqui só vai o período.
   * Datas em yyyy-MM-dd; null = sem limite naquele lado.
   */
  analiseFinanceira(inicio: string | null, fim: string | null): Observable<PontoReceita[]> {
    return this.http.post<PontoReceita[]>(`${this.baseUrl}/FinancialAnalysis`, { inicio, fim });
  }

  /**
   * Confirmação pelo paciente, sem login (POST /Consulta/confirmar). O token do link do WhatsApp vai
   * no corpo, e não na URL da API, para não ficar em logs de acesso.
   */
  confirmar(token: string): Observable<ResultadoConfirmacao> {
    return this.http.post<ResultadoConfirmacao>(`${this.baseUrl}/confirmar`, { token });
  }

  /** Cria o paciente e a consulta numa única chamada (POST /Consulta → procedure InsertConsultation). */
  adicionar(
    dados: PacienteComConsulta,
  ): Observable<{ idPaciente: number; idConsulta: number; message: string }> {
    return this.http.post<{ idPaciente: number; idConsulta: number; message: string }>(this.baseUrl, {
      cpf: dados.cpf,
      ...this.corpo(dados),
    });
  }

  /** Atualiza o paciente e a consulta numa única chamada (PUT /Consulta/{id} → procedure UpdateConsultationById). */
  atualizar(id: number, dados: PacienteComConsulta): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.baseUrl}/${id}`, this.corpo(dados));
  }

  /** Exclui só a consulta (DELETE /Consulta/{id}); o paciente e as outras consultas dele continuam. */
  remover(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.baseUrl}/${id}`);
  }

  /** Corpo comum ao cadastro e à edição: dados editáveis do paciente + dados da consulta (o CPF fica de fora). */
  private corpo(c: PacienteComConsulta) {
    return {
      nome: c.nome,
      telefone: c.telefone,
      cep: c.cep || null,
      logradouro: c.logradouro || null,
      numero: c.numero || null,
      bairro: c.bairro || null,
      statusPagamento: c.statusPagamento,
      dataConsulta: c.dataConsulta,
      duracaoMinutos: c.duracaoMinutos,
      categoria: c.categoria,
      valorConsulta: c.valorConsulta,
      valorDesconto: c.categoria ? c.valorDesconto : 0,
      custoConsulta: c.custoConsulta,
      diaVencimento: c.diaVencimento,
    };
  }
}
