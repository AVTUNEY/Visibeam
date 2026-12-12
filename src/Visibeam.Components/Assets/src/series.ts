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
const noteColor = '#ff9500';
const labelRoom = 46;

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

const translucent = (hex: string, opacity: number) => `rgba(${[1, 3, 5].map(index => parseInt(hex.slice(index, index + 2), 16)).join(',')},${opacity})`;

const marks = (model: SeriesModel) => {
  const marked = new Set(model.markers.map(marker => marker.index));
  return model.values.map((_, index) => (marked.has(index) ? 0 : null));
};

const solid = (model: SeriesModel) => model.values.map((value, index) => (index < model.partialFrom || model.partialFrom < 0 ? value : null));

const running = (model: SeriesModel) => model.values.map((value, index) => (model.partialFrom >= 0 && index >= model.partialFrom - 1 ? value : null));

const stands = (values: (number | null)[], index: number) => values[index] !== null && (values[index - 1] ?? null) === null && (values[index + 1] ?? null) === null;

const symbols = (values: (number | null)[]) => {
  const isBroken = values.some((_, index) => stands(values, index));
  return { showSymbol: isBroken, symbolSize: isBroken ? (_: unknown, point: { dataIndex: number }) => (stands(values, point.dataIndex) ? 7 : 0) : 7 };
};

export const seriesOption = (model: SeriesModel, theme: Theme, width: number): EChartsCoreOption => {
  const bottom = model.ticks[0]?.value ?? 0;
  const top = model.ticks[model.ticks.length - 1]?.value ?? 1;
  const step = (model.ticks[1]?.value ?? 1) - bottom;
  const line = { type: 'line', symbol: 'circle', smooth: 0.35, smoothMonotone: 'x', ...symbols(model.values), silent: true };
  const fade = (strength: number) => ({
    color: { type: 'linear', x: 0, y: 0, x2: 0, y2: 1, colorStops: [{ offset: 0, color: translucent(theme.beam, strength) }, { offset: 1, color: translucent(theme.beam, 0) }] },
  });
  const beam = { itemStyle: { color: theme.beam }, emphasis: { itemStyle: { color: theme.beam, borderColor: theme.raised, borderWidth: 3 }, lineStyle: { width: 3 } }, z: 3 };
  const everyLabel = Math.max(0, Math.ceil(model.axis.length / (width / 96)) - 1);
  const label = { color: theme.ink3, fontFamily: theme.font, fontSize: 12 };
  return {
    animation: !prefersStillness(),
    animationDuration: 200,
    animationDurationUpdate: 200,
    grid: { left: 1, right: labelRoom, top: 16, bottom: 30, containLabel: false },
    xAxis: {
      type: 'category',
      data: model.axis,
      boundaryGap: false,
      axisLine: { onZero: false, lineStyle: { color: theme.rule } },
      axisTick: { show: false },
      splitLine: { show: true, interval: everyLabel, lineStyle: { color: theme.rule, type: [2, 4] } },
      axisLabel: { ...label, margin: 10, hideOverlap: true, alignMinLabel: 'left', alignMaxLabel: 'right', interval: everyLabel },
    },
    yAxis: {
      type: 'value',
      min: bottom,
      max: top,
      interval: step,
      splitLine: { lineStyle: { color: theme.rule } },
      axisLabel: {
        ...label,
        margin: 10,
        formatter: (value: number) => (model.ticks.find(tick => Math.abs(tick.value - value) < step / 2)?.text ?? ''),
      },
      position: 'right',
    },
    tooltip: {
      trigger: 'axis',
      transitionDuration: 0,
      confine: true,
      padding: 0,
      borderWidth: 0,
      backgroundColor: 'transparent',
      extraCssText: 'box-shadow:none',
      axisPointer: { type: 'line', animation: false, lineStyle: { color: theme.guide, width: 1, type: 'solid' } },
      position: (point: number[], _params: unknown, _element: unknown, _rect: unknown, size: { contentSize: number[]; viewSize: number[] }) => {
        const fitsRight = point[0] + size.contentSize[0] < size.viewSize[0];
        return [fitsRight ? point[0] + 14 : point[0] - size.contentSize[0] - 14, 8];
      },
      formatter: (params: { dataIndex: number }[]) => reading(model, params[0].dataIndex),
    },
    series: [
      { ...line, name: model.comparisonName, data: model.comparison, symbol: 'none', emphasis: { disabled: true }, lineStyle: { color: theme.guide, width: 2, type: [1, 5], cap: 'round' }, z: 2 },
      { ...line, name: model.name, ...beam, data: solid(model), lineStyle: { color: theme.beam, width: 2.5, cap: 'round' }, areaStyle: fade(0.3) },
      { ...line, name: model.name, ...beam, data: running(model), lineStyle: { color: theme.beam, width: 2.5, type: [2, 6], cap: 'round' }, areaStyle: fade(0.12) },
      { ...line, name: 'notes', data: marks(model), symbol: 'circle', symbolSize: 10, showSymbol: true, clip: false, emphasis: { disabled: true }, lineStyle: { opacity: 0 }, itemStyle: { color: noteColor, borderColor: theme.raised, borderWidth: 2, opacity: 1 }, z: 6 },
    ],
  };
};
