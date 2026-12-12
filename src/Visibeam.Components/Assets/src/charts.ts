import { LineChart, MapChart } from 'echarts/charts';
import { GeoComponent, GridComponent, TooltipComponent } from 'echarts/components';
import { init, registerMap, use, type ECharts, type EChartsCoreOption } from 'echarts/core';
import { SVGRenderer } from 'echarts/renderers';
import { seriesOption, type SeriesModel } from './series';
import { onThemeChange, readTheme, type Theme } from './theme';
import { worldOption, type WorldModel } from './world';

use([LineChart, MapChart, GeoComponent, GridComponent, TooltipComponent, SVGRenderer]);

type Draw<T> = (model: T, theme: Theme, width: number) => EChartsCoreOption;

class View<T> {
  protected readonly chart: ECharts;
  private readonly resizer: ResizeObserver;
  private readonly stopWatching: () => void;

  constructor(
    protected readonly element: HTMLElement,
    protected model: T,
    private readonly option: Draw<T>,
  ) {
    this.chart = init(element, undefined, { renderer: 'svg' });
    this.draw();
    this.resizer = new ResizeObserver(() => {
      if (this.hasRoom()) {
        this.chart.resize();
        this.draw();
      }
    });
    this.resizer.observe(element);
    this.stopWatching = onThemeChange(() => this.draw());
  }

  update(model: T) {
    this.model = model;
    this.draw();
  }

  dispose() {
    this.resizer.disconnect();
    this.stopWatching();
    this.chart.dispose();
  }

  private hasRoom() {
    return this.element.clientWidth > 0 && this.element.clientHeight > 0;
  }

  private draw() {
    if (this.hasRoom()) {
      this.chart.setOption(this.option(this.model, readTheme(this.element), this.element.clientWidth), { notMerge: true });
    }
  }
}

const navigate = (link: string | null | undefined) => {
  if (link) {
    (window as unknown as { Blazor?: { navigateTo: (url: string) => void } }).Blazor?.navigateTo(link);
  }
};

class SeriesView extends View<SeriesModel> {
  constructor(element: HTMLElement, model: SeriesModel) {
    super(element, model, seriesOption);
    element.style.cursor = model.links.some(Boolean) ? 'pointer' : '';
    this.chart.getZr().on('click', event => {
      const index = this.chart.convertFromPixel({ gridIndex: 0 }, [event.offsetX, event.offsetY])[0];
      navigate(this.model.links[index]);
    });
  }
}

const gone = { update: () => undefined, dispose: () => undefined };

const isShown = (element: HTMLElement | null): element is HTMLElement => element?.isConnected === true;

export const createSeries = (element: HTMLElement | null, model: SeriesModel) => (isShown(element) ? new SeriesView(element, model) : gone);

let world: Promise<void> | undefined;

const loadWorld = async () => {
  const response = await fetch(new URL('./world.json', import.meta.url));
  registerMap('world', await response.json());
};

export const createWorld = async (element: HTMLElement | null, model: WorldModel) => {
  await (world ??= loadWorld());
  return isShown(element) ? new View(element, model, worldOption) : gone;
};
