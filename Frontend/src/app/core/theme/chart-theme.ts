import type { Chart, ChartArea, ChartOptions, PluginOptionsByType } from 'chart.js';
import type { ThemeMode } from './theme.service';

export interface ChartThemePalette {
  readonly textColor: string;
  readonly mutedTextColor: string;
  readonly gridColor: string;
  readonly axisBorderColor: string;
  readonly tooltipBg: string;
  readonly tooltipText: string;
  readonly tooltipBorder: string;
  readonly primaryTeal: string;
  readonly gradientStart: string;
  readonly gradientEnd: string;
  readonly seriesColors: readonly string[];
}

const LIGHT_CHART_PALETTE: ChartThemePalette = {
  textColor: '#475569',
  mutedTextColor: '#64748b',
  gridColor: '#e2e8f0',
  axisBorderColor: '#cbd5e1',
  tooltipBg: '#ffffff',
  tooltipText: '#0f172a',
  tooltipBorder: '#e2e8f0',
  primaryTeal: '#0d9488',
  gradientStart: 'rgba(13, 148, 136, 0.24)',
  gradientEnd: 'rgba(13, 148, 136, 0.0)',
  seriesColors: ['#0d9488', '#3b82f6', '#10b981', '#f59e0b', '#ef4444'],
};

const DARK_CHART_PALETTE: ChartThemePalette = {
  textColor: '#cbd5e1',
  mutedTextColor: '#94a3b8',
  gridColor: '#1e293b',
  axisBorderColor: '#334155',
  tooltipBg: '#162038',
  tooltipText: '#f8fafc',
  tooltipBorder: '#334155',
  primaryTeal: '#14b8a6',
  gradientStart: 'rgba(20, 184, 166, 0.28)',
  gradientEnd: 'rgba(20, 184, 166, 0.0)',
  seriesColors: ['#14b8a6', '#60a5fa', '#34d399', '#fbbf24', '#f87171'],
};

/**
 * Returns the approved Chart.js color palette for the active theme mode.
 */
export function getChartThemePalette(mode: ThemeMode): ChartThemePalette {
  return mode === 'dark' ? DARK_CHART_PALETTE : LIGHT_CHART_PALETTE;
}

/**
 * Creates a vertical linear gradient for Teal area fills in Chart.js datasets.
 */
export function createVerticalAreaGradient(
  ctx: CanvasRenderingContext2D,
  chartArea: ChartArea,
  mode: ThemeMode,
): CanvasGradient {
  const palette = getChartThemePalette(mode);
  const gradient = ctx.createLinearGradient(0, chartArea.top, 0, chartArea.bottom);
  gradient.addColorStop(0, palette.gradientStart);
  gradient.addColorStop(1, palette.gradientEnd);
  return gradient;
}

/**
 * Builds baseline theme-aware Chart.js options for direct `<canvas>` instances.
 */
export function buildThemedChartOptions(mode: ThemeMode): ChartOptions {
  const palette = getChartThemePalette(mode);

  return {
    responsive: true,
    maintainAspectRatio: false,
    color: palette.textColor,
    plugins: {
      legend: {
        labels: {
          color: palette.textColor,
          usePointStyle: true,
        },
      },
      tooltip: {
        backgroundColor: palette.tooltipBg,
        titleColor: palette.tooltipText,
        bodyColor: palette.tooltipText,
        borderColor: palette.tooltipBorder,
        borderWidth: 1,
      },
    },
    scales: {
      x: {
        ticks: { color: palette.mutedTextColor },
        grid: { color: palette.gridColor },
        border: { color: palette.axisBorderColor },
      },
      y: {
        ticks: { color: palette.mutedTextColor },
        grid: { color: palette.gridColor },
        border: { color: palette.axisBorderColor },
      },
    },
  };
}

/**
 * Updates an existing Chart.js instance in place when the application theme changes,
 * avoiding full chart teardown/recreation.
 */
export function applyChartTheme(chart: Chart, mode: ThemeMode): void {
  const palette = getChartThemePalette(mode);
  const options = chart.options;

  options.color = palette.textColor;

  if (options.plugins) {
    const plugins = options.plugins as PluginOptionsByType<'line'>;
    if (plugins.legend?.labels) {
      plugins.legend.labels.color = palette.textColor;
    }
    if (plugins.tooltip) {
      plugins.tooltip.backgroundColor = palette.tooltipBg;
      plugins.tooltip.titleColor = palette.tooltipText;
      plugins.tooltip.bodyColor = palette.tooltipText;
      plugins.tooltip.borderColor = palette.tooltipBorder;
    }
  }

  if (options.scales) {
    for (const scale of Object.values(options.scales)) {
      if (!scale) {
        continue;
      }
      if (scale.ticks) {
        scale.ticks.color = palette.mutedTextColor;
      }
      if (scale.grid) {
        scale.grid.color = palette.gridColor;
      }
      if ('border' in scale && scale.border) {
        scale.border.color = palette.axisBorderColor;
      }
    }
  }

  chart.update('none');
}
