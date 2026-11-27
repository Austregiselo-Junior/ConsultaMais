import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_URL } from '../api.config';
import { Endereco } from '../models/paciente';

@Injectable({ providedIn: 'root' })
export class CepService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URL}/Cep`;

  /**
   * Endereço do CEP (GET /Cep/{cep}). Quem consulta o ViaCEP é a nossa API, que devolve
   * só logradouro e bairro. Erros: 400 (formato inválido), 404 (não encontrado), 502 (ViaCEP fora do ar).
   * @param cep 8 dígitos, sem máscara.
   */
  buscar(cep: string): Observable<Endereco> {
    return this.http.get<Endereco>(`${this.baseUrl}/${cep}`);
  }
}
