import { Component, Input } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { PacienteComConsulta } from '../../models/paciente';

/** Campos do paciente e da consulta usados nos modais de cadastro e de edição. */
@Component({
  selector: 'app-paciente-form',
  imports: [FormsModule],
  templateUrl: './paciente-form.html',
})
export class PacienteForm {
  @Input({ required: true }) paciente!: PacienteComConsulta;
  @Input() prefixo = '';
  /** Na edição o CPF não pode ser alterado (PUT /Paciente só aceita nome, telefone, CEP e situação do pagamento). */
  @Input() edicao = false;
}
