import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';
import { Paciente, PacienteLinha } from '../models/paciente';

@Injectable({ providedIn: 'root' })
export class PacienteService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Paciente`;

  listar(): Observable<PacienteLinha[]> {
    return this.http.get<PacienteLinha[]>(`${this.baseUrl}/TabelaSimples`);
  }

  obter(id: number): Observable<Paciente> {
    return this.http.get<Paciente>(`${this.baseUrl}/${id}`);
  }

  adicionar(paciente: Paciente): Observable<Paciente> {
    // O dono do paciente vem do token da sessão (enviado pelo interceptor)
    const { nome, telefone, cpf, cep, statusPagamento } = paciente;
    return this.http.post<Paciente>(this.baseUrl, { nome, telefone, cpf, cep: cep || null, statusPagamento });
  }

  atualizar(id: number, paciente: Paciente): Observable<Paciente> {
    const { nome, telefone, cep, statusPagamento } = paciente;
    return this.http.put<Paciente>(`${this.baseUrl}/${id}`, { nome, telefone, cep: cep || null, statusPagamento });
  }

  remover(id: number): Observable<unknown> {
    return this.http.delete(`${this.baseUrl}/${id}`);
  }
}
