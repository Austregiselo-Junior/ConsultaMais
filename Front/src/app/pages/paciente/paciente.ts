import { CurrencyPipe, DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, map, of, switchMap, throwError } from 'rxjs';

import { Footer } from '../../components/footer/footer';
import { Modal } from '../../components/modal/modal';
import { Navbar } from '../../components/navbar/navbar';
import { PacienteForm } from '../../components/paciente-form/paciente-form';
import { PacienteComConsulta, PacienteLinha } from '../../models/paciente';
import { ConsultaService } from '../../services/consulta.service';
import { PacienteService } from '../../services/paciente.service';
import { formatarCpf } from '../../utils/formatar-cpf';
import { mensagemDeErro } from '../../utils/mensagem-erro';

const pacienteVazio = (): PacienteComConsulta => ({
  nome: '',
  telefone: '',
  cpf: '',
  cep: '',
  dataConsulta: '',
  duracaoMinutos: 50,
  categoria: false,
  statusPagamento: 'Regular',
  valorConsulta: 0,
  valorDesconto: 0,
  valorPago: 0,
  diaVencimento: 10,
});

/** Minúsculas e sem acentos, para a busca ignorar "Antônio" x "antonio". */
const normalizar = (texto: string): string =>
  texto.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');

/** Data ISO da consulta no formato exibido na tabela (dd/MM/yyyy). */
const formatarData = (data: string): string => {
  const d = new Date(data);
  if (isNaN(d.getTime())) return '';
  const dois = (n: number) => String(n).padStart(2, '0');
  return `${dois(d.getDate())}/${dois(d.getMonth() + 1)}/${d.getFullYear()}`;
};

@Component({
  selector: 'app-paciente',
  imports: [DatePipe, CurrencyPipe, NgTemplateOutlet, RouterLink, Navbar, Footer, Modal, PacienteForm],
  templateUrl: './paciente.html',
  styleUrl: '../../utils/GenericStyler.css',
})
export class PacientePage implements OnInit {
  private readonly pacienteService = inject(PacienteService);
  private readonly consultaService = inject(ConsultaService);

  protected readonly formatarCpf = formatarCpf;
  protected readonly pacientes = signal<PacienteLinha[]>([]);
  // Texto digitado na ferramenta de busca
  protected readonly busca = signal('');
  // Lista exibida na tabela: filtra por nome, telefone, CPF ou data da consulta (dd/MM/yyyy)
  protected readonly pacientesFiltrados = computed(() => {
    const termo = normalizar(this.busca().trim());
    if (!termo) return this.pacientes();
    return this.pacientes().filter((p) =>
      [p.nome, p.telefone, p.cpf, formatarData(p.dataConsulta)].some((campo) =>
        normalizar(campo ?? '').includes(termo),
      ),
    );
  });
  protected readonly showModalNovoPaciente = signal(false);
  protected readonly pacienteEditando = signal<PacienteComConsulta | null>(null);
  protected readonly pacienteDetalhes = signal<PacienteComConsulta | null>(null);
  protected novoPaciente = pacienteVazio();
  // Mensagem da API exibida no alerta (dentro do modal aberto ou no topo da página)
  protected readonly erro = signal<string | null>(null);

  ngOnInit(): void {
    this.fetchPacientes();
  }

  protected fetchPacientes(): void {
    this.pacienteService.listar().subscribe({
      next: (pacientes) => this.pacientes.set(pacientes),
      error: (err) => {
        console.error('Erro ao buscar pacientes:', err.message);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected abrirNovoPaciente(): void {
    this.erro.set(null);
    this.showModalNovoPaciente.set(true);
  }

  protected fecharNovoPaciente(): void {
    this.erro.set(null);
    this.showModalNovoPaciente.set(false);
  }

  protected fecharEdicao(): void {
    this.erro.set(null);
    this.pacienteEditando.set(null);
  }

  protected limparNovoPaciente(): void {
    this.novoPaciente = pacienteVazio();
  }

  protected handleAddPaciente(): void {
    const dados = this.novoPaciente;
    this.erro.set(null);

    // A API separa paciente e consulta: cria o paciente e usa o id retornado na consulta.
    // O usuário dono dos dois registros vem do token da sessão.
    this.pacienteService
      .adicionar(dados)
      .pipe(
        switchMap((paciente) =>
          this.consultaService.adicionar({ ...dados, fkIdPaciente: paciente.idPaciente }).pipe(
            // Consulta recusada (data passada, conflito de horário...): remove o paciente recém-criado
            // para que a nova tentativa não esbarre em "CPF já cadastrado", e repassa o erro original
            catchError((err) =>
              this.pacienteService.remover(paciente.idPaciente!).pipe(
                catchError(() => of(null)),
                switchMap(() => throwError(() => err)),
              ),
            ),
          ),
        ),
      )
      .subscribe({
        next: (resposta) => {
          console.log('Paciente adicionado:', resposta);
          this.showModalNovoPaciente.set(false);
          this.novoPaciente = pacienteVazio();
          this.fetchPacientes();
        },
        error: (err) => {
          console.error('Erro ao adicionar paciente:', err);
          this.erro.set(mensagemDeErro(err));
        },
      });
  }

  protected handleDetalhesClick(linha: PacienteLinha): void {
    this.erro.set(null);
    this.carregarCompleto(linha).subscribe({
      next: (paciente) => this.pacienteDetalhes.set(paciente),
      error: (err) => {
        console.error('Erro ao carregar detalhes:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleEditClick(linha: PacienteLinha): void {
    this.erro.set(null);
    this.carregarCompleto(linha).subscribe({
      // datetime-local só aceita yyyy-MM-ddTHH:mm
      next: (paciente) =>
        this.pacienteEditando.set({
          ...paciente,
          dataConsulta: paciente.dataConsulta?.slice(0, 16) ?? '',
        }),
      error: (err) => {
        console.error('Erro ao carregar paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleEditPaciente(): void {
    const paciente = this.pacienteEditando();
    if (!paciente?.idPaciente || !paciente.idConsulta) return;
    this.erro.set(null);

    forkJoin([
      this.pacienteService.atualizar(paciente.idPaciente, paciente),
      this.consultaService.atualizar(paciente.idConsulta, paciente),
    ]).subscribe({
      next: (resposta) => {
        console.log('Paciente atualizado:', resposta);
        this.pacienteEditando.set(null);
        this.fetchPacientes();
      },
      error: (err) => {
        console.error('Erro ao atualizar paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  protected handleDeletePaciente(linha: PacienteLinha): void {
    this.erro.set(null);

    // A trigger da API remove as consultas do paciente
    this.pacienteService.remover(linha.idPaciente).subscribe({
      next: () => {
        console.log('Paciente excluído:', linha.idPaciente);
        this.fetchPacientes();
      },
      error: (err) => {
        console.error('Erro ao excluir paciente:', err);
        this.erro.set(mensagemDeErro(err));
      },
    });
  }

  /** Junta a linha da tabela com os dados da consulta correspondente. */
  private carregarCompleto(linha: PacienteLinha): Observable<PacienteComConsulta> {
    // O CEP vem do cadastro do paciente; os demais dados, da consulta
    return forkJoin([this.consultaService.listar(), this.pacienteService.obter(linha.idPaciente)]).pipe(
      map(([consultas, paciente]) => {
        const consulta = consultas.find((c) => c.idConsulta === linha.idConsulta);
        return { ...pacienteVazio(), ...consulta, ...linha, cep: paciente.cep ?? '' };
      }),
    );
  }
}
