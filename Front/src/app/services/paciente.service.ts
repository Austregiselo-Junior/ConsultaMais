import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';
import { StatusPagamento } from '../models/paciente';

/**
 * Situação do pagamento e exclusão de pacientes. A leitura vem do ConsultaService (GET /Consulta e /Consulta/GetTableData),
 * e o cadastro e a edição são feitos junto com a consulta (ConsultaService.adicionar / atualizar).
 */
@Injectable({ providedIn: 'root' })
export class PacienteService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Paciente`;

  /** Altera a situação do pagamento (PATCH /Paciente/{id}/StatusPagamento → SetPatientPaymentStatus).
   *  adimplente = true → 'Adimplente'; false → 'Inadimplente'. Devolve o valor gravado no banco. */
  alterarStatusPagamento(id: number, adimplente: boolean): Observable<{ statusPagamento: StatusPagamento }> {
    return this.http.patch<{ statusPagamento: StatusPagamento }>(`${this.baseUrl}/${id}/StatusPagamento`, {
      adimplente,
    });
  }

  remover(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.baseUrl}/${id}`);
  }
}
