import { Component, ElementRef, OnDestroy, effect, input, viewChild } from '@angular/core';
import {
  CategoryScale,
  Chart,
  LineController,
  LineElement,
  LinearScale,
  PointElement,
  Tooltip,
} from 'chart.js';

import { PontoReceita } from '../../models/paciente';

Chart.register(CategoryScale, LinearScale, LineController, LineElement, PointElement, Tooltip);

const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const dataHora = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' });

/** Gráfico de linha: data da consulta (eixo X) x receita da consulta (eixo Y). */
@Component({
  selector: 'app-grafico-receita',
  template: `
    <div class="grafico-area">
      <canvas #canvas role="img" aria-label="Gráfico de linha da receita por consulta ao longo do tempo"></canvas>
    </div>
  `,
  styles: `
    .grafico-area {
      position: relative;
      height: 320px;
    }
  `,
})
export class GraficoReceita implements OnDestroy {
  readonly pontos = input.required<PontoReceita[]>();
  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private grafico?: Chart<'line', number[], string>;

  constructor() {
    // Cria o gráfico na primeira vez e só atualiza os dados quando o filtro muda
    effect(() => {
      const pontos = this.pontos();
      const labels = pontos.map((p) => dataHora.format(new Date(p.data)));
      const valores = pontos.map((p) => p.receita);

      if (this.grafico) {
        this.grafico.data.labels = labels;
        this.grafico.data.datasets[0].data = valores;
        this.grafico.update();
        return;
      }

      this.grafico = new Chart<'line', number[], string>(this.canvas().nativeElement, {
        type: 'line',
        data: {
          labels,
          datasets: [
            {
              data: valores,
              borderColor: '#196a99',
              backgroundColor: '#196a99',
              borderWidth: 2,
              pointRadius: 4,
              pointHoverRadius: 6,
              pointBorderColor: '#ffffff',
              pointBorderWidth: 2,
            },
          ],
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          interaction: { mode: 'index', intersect: false },
          plugins: {
            tooltip: { callbacks: { label: (item) => `Receita: ${moeda.format(item.parsed.y ?? 0)}` } },
          },
          scales: {
            x: { title: { display: true, text: 'Data da consulta' }, grid: { display: false } },
            y: {
              title: { display: true, text: 'Receita (valor final − custo)' },
              ticks: { callback: (valor) => moeda.format(Number(valor)) },
              grid: { color: 'rgba(0, 0, 0, 0.08)' },
            },
          },
        },
      });
    });
  }

  ngOnDestroy(): void {
    this.grafico?.destroy();
  }
}
