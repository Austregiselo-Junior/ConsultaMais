import { Component, input, output } from '@angular/core';

/** Modal no estilo Bootstrap; o componente pai controla a exibição com @if. */
@Component({
  selector: 'app-modal',
  templateUrl: './modal.html',
  styleUrl: './modal.css',
})
export class Modal {
  readonly titulo = input.required<string>();
  readonly fechar = output<void>();
}
