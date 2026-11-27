import { Component, input, output } from '@angular/core';

/** Modal no estilo Bootstrap; o componente pai controla a exibição com @if. */
@Component({
  selector: 'app-modal',
  templateUrl: './modal.html',
  styleUrl: './modal.css',
})
export class Modal {
  readonly titulo = input.required<string>();
  /** Classe extra do modal-dialog do Bootstrap (ex.: 'modal-lg', 'modal-xl'). */
  readonly tamanho = input('');
  readonly fechar = output<void>();
}
