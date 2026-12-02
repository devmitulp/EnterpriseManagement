import { TestBed } from '@angular/core/testing';
import { ChartData } from 'chart.js';
import { vi } from 'vitest';
import { ThemeService } from '@core/theme/theme.service';

const mockChartInstances: Array<{
  type: string;
  data: unknown;
  options: Record<string, unknown>;
  update: ReturnType<typeof vi.fn>;
  destroy: ReturnType<typeof vi.fn>;
}> = [];

vi.mock('chart.js', () => {
  class MockChart {
    static register = vi.fn();
    type: string;
    data: unknown;
    options: Record<string, unknown>;
    update = vi.fn();
    destroy = vi.fn();

    constructor(
      _ctx: unknown,
      config: { type: string; data: unknown; options: Record<string, unknown> },
    ) {
      this.type = config.type;
      this.data = config.data;
      this.options = config.options;
      mockChartInstances.push(this);
    }
  }

  return {
    Chart: MockChart,
    registerables: [],
  };
});

import { ChartCanvasComponent } from './chart-canvas.component';

describe('ChartCanvasComponent', () => {
  const sampleData: ChartData = {
    labels: ['Jan', 'Feb'],
    datasets: [{ label: 'Revenue', data: [100, 200] }],
  };

  beforeEach(async () => {
    mockChartInstances.length = 0;
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(
      {} as CanvasRenderingContext2D,
    );

    await TestBed.configureTestingModule({
      imports: [ChartCanvasComponent],
    }).compileComponents();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('initializes Chart instance, updates on data/options change, and recreates on type change', () => {
    const fixture = TestBed.createComponent(ChartCanvasComponent);
    fixture.componentRef.setInput('type', 'line');
    fixture.componentRef.setInput('data', sampleData);
    fixture.componentRef.setInput('ariaLabel', 'Monthly revenue chart');
    fixture.detectChanges();

    expect(mockChartInstances.length).toBe(1);
    const firstChart = mockChartInstances[0];
    expect(firstChart.type).toBe('line');

    firstChart.update.mockClear();

    // Data update -> updates in place without recreating
    const updatedData: ChartData = {
      labels: ['Jan', 'Feb', 'Mar'],
      datasets: [{ label: 'Revenue', data: [100, 200, 300] }],
    };
    fixture.componentRef.setInput('data', updatedData);
    fixture.detectChanges();

    expect(mockChartInstances.length).toBe(1);
    expect(firstChart.update).toHaveBeenCalledTimes(1);

    // Type change -> destroys old instance and creates new one
    fixture.componentRef.setInput('type', 'bar');
    fixture.detectChanges();

    expect(firstChart.destroy).toHaveBeenCalledTimes(1);
    expect(mockChartInstances.length).toBe(2);
    expect(mockChartInstances[1].type).toBe('bar');
  });

  it('updates theme via ThemeService without recreating and destroys on component destroy', () => {
    const themeService = TestBed.inject(ThemeService);
    themeService.setTheme('light', false);

    const fixture = TestBed.createComponent(ChartCanvasComponent);
    fixture.componentRef.setInput('type', 'line');
    fixture.componentRef.setInput('data', sampleData);
    fixture.componentRef.setInput('ariaLabel', 'Theme chart');
    fixture.detectChanges();

    expect(mockChartInstances.length).toBe(1);
    const chart = mockChartInstances[0];

    themeService.setTheme('dark', false);
    fixture.detectChanges();

    expect(mockChartInstances.length).toBe(1);
    expect(chart.update).toHaveBeenCalledWith('none');

    fixture.destroy();
    expect(chart.destroy).toHaveBeenCalledTimes(1);
  });

  it('maintains multiple independent ChartCanvasComponent instances safely', () => {
    const fixtureA = TestBed.createComponent(ChartCanvasComponent);
    fixtureA.componentRef.setInput('type', 'line');
    fixtureA.componentRef.setInput('data', sampleData);
    fixtureA.componentRef.setInput('ariaLabel', 'Chart A');
    fixtureA.detectChanges();

    const fixtureB = TestBed.createComponent(ChartCanvasComponent);
    fixtureB.componentRef.setInput('type', 'bar');
    fixtureB.componentRef.setInput('data', sampleData);
    fixtureB.componentRef.setInput('ariaLabel', 'Chart B');
    fixtureB.detectChanges();

    expect(mockChartInstances.length).toBe(2);
    fixtureA.destroy();
    expect(mockChartInstances[0].destroy).toHaveBeenCalledTimes(1);
    expect(mockChartInstances[1].destroy).not.toHaveBeenCalled();

    fixtureB.destroy();
    expect(mockChartInstances[1].destroy).toHaveBeenCalledTimes(1);
  });
});
