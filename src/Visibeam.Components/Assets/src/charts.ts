import { LineChart } from 'echarts/charts';
import { GridComponent, TooltipComponent } from 'echarts/components';
import { init, use, type ECharts } from 'echarts/core';
import { SVGRenderer } from 'echarts/renderers';
import { seriesOption, type SeriesModel } from './series';
import { onThemeChange, readTheme } from './theme';

use([LineChart, GridComponent, TooltipComponent, SVGRenderer]);

class SeriesView {
  private readonly chart: ECharts;
  private readonly resizer: ResizeObserver;
  private readonly stopWatching: () => void;

  constructor(
    private readonly element: HTMLElement,
    private model: SeriesModel,
  ) {
    this.chart = init(element, undefined, { renderer: 'svg' });
    this.draw();
    this.resizer = new ResizeObserver(() => {
      this.chart.resize();
      this.draw();
    });
    this.resizer.observe(element);
    this.stopWatching = onThemeChange(() => this.draw());
    this.chart.getZr().on('click', event => this.follow([event.offsetX, event.offsetY]));
  }

  update(model: SeriesModel) {
    this.model = model;
    this.draw();
  }

  dispose() {
    this.resizer.disconnect();
    this.stopWatching();
    this.chart.dispose();
  }

  private draw() {
    this.element.style.cursor = this.model.links.some(Boolean) ? 'pointer' : '';
    this.chart.setOption(seriesOption(this.model, readTheme(this.element), this.element.clientWidth), { notMerge: true });
  }

  private follow(point: number[]) {
    const index = this.chart.convertFromPixel({ gridIndex: 0 }, point)[0];
    const link = this.model.links[index];
    const blazor = (window as unknown as { Blazor?: { navigateTo: (url: string) => void } }).Blazor;
    if (link) {
      blazor?.navigateTo(link);
    }
  }
}

export const createSeries = (element: HTMLElement, model: SeriesModel) => new SeriesView(element, model);
