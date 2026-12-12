import type { EChartsCoreOption } from 'echarts/core';
import { prefersStillness, type Theme } from './theme';

export interface SeriesModel {
  axis: string[];
  moments: string[];
  values: (number | null)[];
  texts: string[];
  comparison: (number | null)[];
  comparisonTexts: string[];
  comparisonMoments: string[];
  ticks: { value: number; text: string }[];
  partialFrom: number;
  links: (string | null)[];
  markers: { index: number; moment: string; text: string }[];
  name: string;
  comparisonName: string;
}

const mostNotesInReading = 4;
const markSize = [2, 12];

const escapeHtml = (text: string) => text.replace(/[&<>"']/g, character => `&#${character.charCodeAt(0)};`);

const reading = (model: SeriesModel, index: number) => {
  const previous = model.comparisonTexts[index]
    ? `<div class="reading-then"><span>${escapeHtml(model.comparisonMoments[index])}</span><span>${escapeHtml(model.comparisonTexts[index])}</span></div>`
    : '';
  const notes = model.markers
    .filter(marker => marker.index === index)
    .slice(0, mostNotesInReading)
    .map(marker => `<p class="reading-note"><span>${escapeHtml(marker.moment)}</span> ${escapeHtml(marker.text)}</p>`)
    .join('');
  return `<div class="reading"><div class="reading-now"><span>${escapeHtml(model.moments[index])}</span><strong>${escapeHtml(model.texts[index])}</strong></div>${previous}${notes}</div>`;
};

const marks = (model: SeriesModel) => {
  const marked = new Set(model.markers.map(marker => marker.index));
  return model.values.map((_, index) => (marked.has(index) ? 0 : null));
};

const solid = (model: SeriesModel) => model.values.map((value, index) => (index < model.partialFrom || model.partialFrom < 0 ? value : null));

const running = (model: SeriesModel) => model.values.map((value, index) => (model.partialFrom >= 0 && index >= model.partialFrom - 1 ? value : null));

export const seriesOption = (model: SeriesModel, theme: Theme, width: number): EChartsCoreOption => {
  const top = model.ticks[model.ticks.length - 1]?.value ?? 1;
  const step = model.ticks[1]?.value ?? 1;
  const line = { type: 'line', symbol: 'circle', symbolSize: 7, showSymbol: model.values.length === 1, silent: true, emphasis: { disabled: true } };
  const label = { color: theme.ink3, fontFamily: theme.font, fontSize: 12 };
  return {
    animation: !prefersStillness(),
    animationDuration: 200,
    animationDurationUpdate: 200,
    grid: { left: 1, right: 1, top: 24, bottom: 28, containLabel: false },
    xAxis: {
      type: 'category',
      data: model.axis,
      boundaryGap: false,
      axisLine: { lineStyle: { color: theme.ink3 } },
      axisTick: { show: false },
      axisLabel: { ...label, margin: 10, hideOverlap: true, alignMinLabel: 'left', alignMaxLabel: 'right', interval: Math.max(0, Math.ceil(model.axis.length / (width / 78)) - 1) },
    },
    yAxis: {
      type: 'value',
      min: 0,
      max: top,
      interval: step,
      splitLine: { lineStyle: { color: theme.rule } },
      axisLabel: {
        ...label,
        inside: true,
        margin: 0,
        verticalAlign: 'bottom',
        padding: [0, 0, 3, 0],
        formatter: (value: number) => (value === 0 ? '' : model.ticks.find(tick => tick.value === value)?.text ?? ''),
      },
      z: 5,
    },
    tooltip: {
      trigger: 'axis',
      transitionDuration: 0,
      confine: true,
      padding: 0,
      borderWidth: 0,
      backgroundColor: 'transparent',
      extraCssText: 'box-shadow:none',
      axisPointer: { type: 'line', animation: false, lineStyle: { color: theme.beam, width: 1, type: 'solid' } },
      position: (point: number[], _params: unknown, _element: unknown, _rect: unknown, size: { contentSize: number[]; viewSize: number[] }) => {
        const fitsRight = point[0] + size.contentSize[0] < size.viewSize[0];
        return [fitsRight ? point[0] + 1 : point[0] - size.contentSize[0] - 1, 0];
      },
      formatter: (params: { dataIndex: number }[]) => reading(model, params[0].dataIndex),
    },
    series: [
      { ...line, name: model.comparisonName, data: model.comparison, symbol: 'none', lineStyle: { color: theme.ink3, width: 1.25, type: [2, 4] }, z: 2 },
      { ...line, name: model.name, data: solid(model), lineStyle: { color: theme.beam, width: 2 }, itemStyle: { color: theme.beam }, areaStyle: { color: theme.wash, opacity: 0.45 }, z: 3 },
      { ...line, name: model.name, data: running(model), lineStyle: { color: theme.beam, width: 2, type: [5, 4] }, itemStyle: { color: theme.beam }, areaStyle: { color: theme.wash, opacity: 0.2 }, z: 3 },
      { ...line, name: 'notes', data: marks(model), symbol: 'rect', symbolSize: markSize, symbolOffset: [0, '-50%'], showSymbol: true, clip: false, lineStyle: { opacity: 0 }, itemStyle: { color: theme.ink, opacity: 1 }, z: 6 },
    ],
  };
};
