import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';

import { API_URL } from '../api.config';
import { AuthService } from './auth.service';

/** Ações da tela de consultas quando a API avisa de uma mudança. */
export interface OuvintesConsulta {
  /** O paciente confirmou a consulta pelo link do lembrete. */
  confirmada: (idConsulta: number) => void;
  /** A conexão voltou depois de cair: eventos podem ter sido perdidos, então a tela recarrega a lista. */
  reconectado: () => void;
}

/**
 * Conexão em tempo real (SignalR) com o hub /hubs/consulta da API.
 * O token vai em ?access_token= (WebSocket não envia o header Authorization); a API só aceita isso nessa rota.
 */
@Injectable({ providedIn: 'root' })
export class ConsultaTempoRealService {
  private readonly authService = inject(AuthService);
  private conexao: HubConnection | null = null;

  conectar(ouvintes: OuvintesConsulta): void {
    this.desconectar();

    const conexao = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/consulta`, { accessTokenFactory: () => this.authService.token ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    conexao.on('ConsultaConfirmada', ({ idConsulta }: { idConsulta: number }) => ouvintes.confirmada(idConsulta));
    conexao.onreconnected(() => ouvintes.reconectado());

    // Sem tempo real a tela continua funcionando (a lista é recarregada a cada ação do usuário)
    conexao.start().catch((err) => console.warn('Tempo real indisponível:', err));
    this.conexao = conexao;
  }

  desconectar(): void {
    this.conexao?.stop();
    this.conexao = null;
  }
}
