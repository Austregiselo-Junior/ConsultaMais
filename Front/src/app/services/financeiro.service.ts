import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';

export interface ReceitaMensalResposta {
  receitaMensal: number;
}

@Injectable({ providedIn: 'root' })
export class FinanceiroService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Financeiro`;

  calcularReceita(custoMensal: number): Observable<ReceitaMensalResposta> {
    return this.http.post<ReceitaMensalResposta>(`${this.baseUrl}/ReceitaMensal`, { custoMensal });
  }
}
