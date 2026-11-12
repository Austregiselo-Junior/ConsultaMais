import { AfterViewInit, Component, ElementRef, OnDestroy, viewChild } from '@angular/core';
import {
  CategoryScale,
  Chart,
  LineController,
  LineElement,
  LinearScale,
  PointElement,
  Tooltip,
} from 'chart.js';

Chart.register(CategoryScale, LinearScale, LineController, LineElement, PointElement, Tooltip);

const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

/** Gráfico de linha da receita mensal ao longo do tempo. */
@Component({
  selector: 'app-grafic',
  templateUrl: './grafic.html',
  styleUrl: './grafic.css',
})
export class Grafic implements AfterViewInit, OnDestroy {
  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('graficoReceita');
  private grafico?: Chart<'line', number[], string>;

  ngAfterViewInit(): void {
    // Começa sem dados: os pontos virão da API.
    this.grafico = new Chart<'line', number[], string>(this.canvas().nativeElement, {
      type: 'line',
      data: {
        labels: [],
        datasets: [
          {
            data: [],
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
          tooltip: { callbacks: { label: (item) => moeda.format(item.parsed.y ?? 0) } },
        },
        scales: {
          x: { title: { display: true, text: 'Data' }, grid: { display: false } },
          y: {
            title: { display: true, text: 'Receita mensal' },
            ticks: { callback: (valor) => moeda.format(Number(valor)) },
            grid: { color: 'rgba(0, 0, 0, 0.08)' },
          },
        },
      },
    });
  }

  ngOnDestroy(): void {
    this.grafico?.destroy();
  }
}
