import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';
import { Consulta } from '../models/paciente';

@Injectable({ providedIn: 'root' })
export class ConsultaService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Consulta`;

  listar(): Observable<Consulta[]> {
    return this.http.get<Consulta[]>(this.baseUrl);
  }

  adicionar(consulta: Consulta): Observable<unknown> {
    return this.http.post(this.baseUrl, this.corpo(consulta));
  }

  atualizar(id: number, consulta: Consulta): Observable<unknown> {
    return this.http.put(`${this.baseUrl}/${id}`, this.corpo(consulta));
  }

  private corpo(c: Consulta) {
    return {
      dataConsulta: c.dataConsulta,
      duracaoMinutos: c.duracaoMinutos,
      categoria: c.categoria,
      statusPagamento: c.statusPagamento,
      valorConsulta: c.valorConsulta,
      valorPago: c.valorPago,
      vencimento: c.vencimento,
      fkIdPaciente: c.fkIdPaciente,
    };
  }
}
