import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

import { ResultadoConfirmacao } from '../../models/paciente';
import { ConsultaService } from '../../services/consulta.service';
import { mensagemDeErro } from '../../utils/mensagem-erro';

/** Etapas da página: aguardando o clique, enviando, concluída ou com erro. */
type EstadoConfirmacao = 'aguardando' | 'enviando' | 'confirmada' | 'erro';

/**
 * Página pública (sem login) aberta pelo link do lembrete de WhatsApp: /confirmar?token=...
 * A confirmação só acontece no clique do botão (e não ao abrir a página), para que a pré-visualização
 * de links do WhatsApp ou outros robôs não confirmem a consulta no lugar do paciente.
 */
@Component({
  selector: 'app-confirmar',
  imports: [DatePipe],
  templateUrl: './confirmar.html',
  styleUrl: '../login/login.css',
})
export class ConfirmarPage implements OnInit {
  private readonly consultaService = inject(ConsultaService);
  private readonly route = inject(ActivatedRoute);

  private token = '';
  protected readonly estado = signal<EstadoConfirmacao>('aguardando');
  protected readonly resultado = signal<ResultadoConfirmacao | null>(null);
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    this.token = this.route.snapshot.queryParamMap.get('token') ?? '';
    if (!this.token) {
      this.estado.set('erro');
      this.erro.set('Link de confirmação inválido. Use o link enviado no lembrete de WhatsApp.');
    }
  }

  protected confirmar(): void {
    this.estado.set('enviando');
    this.consultaService.confirmar(this.token).subscribe({
      next: (resultado) => {
        this.resultado.set(resultado);
        this.estado.set('confirmada');
      },
      error: (err) => {
        // 404 = link inválido, substituído por um lembrete mais novo, ou consulta já passou/remarcada
        this.erro.set(mensagemDeErro(err));
        this.estado.set('erro');
      },
    });
  }
}
