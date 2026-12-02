import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  untracked,
  viewChild,
} from '@angular/core';
import { Chart, ChartData, ChartOptions, ChartType, registerables } from 'chart.js';
import { applyChartTheme, buildThemedChartOptions } from '@core/theme/chart-theme';
import { ThemeService } from '@core/theme/theme.service';

Chart.register(...registerables);

function mergeChartOptions(base: ChartOptions, custom: ChartOptions): ChartOptions {
  return {
    ...base,
    ...custom,
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      ...base.plugins,
      ...custom.plugins,
    },
    scales: custom.scales ? { ...base.scales, ...custom.scales } : base.scales,
  };
}

/**
 * ChartCanvasComponent
 *
 * Reusable native HTML5 <canvas> host for direct Chart.js 4.6.1 rendering.
 * Synchronizes Light/Dark theme via ThemeService and cleans up via DestroyRef.
 */
@Component({
  selector: 'app-chart-canvas',
  imports: [],
  templateUrl: './chart-canvas.component.html',
  styleUrl: './chart-canvas.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChartCanvasComponent {
  private readonly themeService = inject(ThemeService);
  private readonly destroyRef = inject(DestroyRef);

  readonly type = input.required<ChartType>();
  readonly data = input.required<ChartData>();
  readonly options = input<ChartOptions>({});
  readonly ariaLabel = input.required<string>();

  private readonly canvasRef = viewChild<ElementRef<HTMLCanvasElement>>('canvasEl');

  private chartInstance: Chart | null = null;
  private currentType: ChartType | null = null;

  constructor() {
    effect(() => {
      const canvas = this.canvasRef()?.nativeElement;
      const chartType = this.type();
      const chartData = this.data();
      const customOptions = this.options();

      if (!canvas) {
        return;
      }

      const activeTheme = untracked(() => this.themeService.theme());
      const mergedOptions = mergeChartOptions(buildThemedChartOptions(activeTheme), customOptions);

      if (this.chartInstance && this.currentType !== chartType) {
        this.chartInstance.destroy();
        this.chartInstance = null;
      }

      if (!this.chartInstance) {
        const ctx = canvas.getContext('2d');
        if (!ctx) {
          return;
        }
        this.chartInstance = new Chart(ctx, {
          type: chartType,
          data: chartData,
          options: mergedOptions,
        });
        this.currentType = chartType;
      } else {
        this.chartInstance.data = chartData;
        this.chartInstance.options = mergedOptions;
        this.chartInstance.update();
      }
    });

    effect(() => {
      const mode = this.themeService.theme();
      if (this.chartInstance) {
        applyChartTheme(this.chartInstance, mode);
      }
    });

    this.destroyRef.onDestroy(() => {
      this.chartInstance?.destroy();
      this.chartInstance = null;
      this.currentType = null;
    });
  }
}
