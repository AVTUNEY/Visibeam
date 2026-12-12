import { prefersStillness, type Theme } from './theme';

export interface WorldModel {
  places: { code: string; name: string; text: string; fraction: number }[];
}

const channel = (hex: string, index: number) => parseInt(hex.slice(1 + index * 2, 3 + index * 2), 16);

const mix = (from: string, to: string, amount: number) =>
  `#${[0, 1, 2]
    .map(index => Math.round(channel(from, index) + (channel(to, index) - channel(from, index)) * amount))
    .map(value => value.toString(16).padStart(2, '0'))
    .join('')}`;

const escapeHtml = (text: string) => text.replace(/[&<>"']/g, character => `&#${character.charCodeAt(0)};`);

export const worldOption = (model: WorldModel, theme: Theme) => {
  const highest = Math.max(...model.places.map(place => place.fraction), 0);
  const byCode = new Map(model.places.map(place => [place.code, place]));
  return {
    animation: !prefersStillness(),
    animationDuration: 200,
    tooltip: {
      trigger: 'item',
      transitionDuration: 0,
      confine: true,
      padding: 0,
      borderWidth: 0,
      backgroundColor: 'transparent',
      extraCssText: 'box-shadow:none',
      formatter: ({ name }: { name: string }) => {
        const place = byCode.get(name);
        return place
          ? `<div class="reading"><div class="reading-now"><span>${escapeHtml(place.name)}</span><strong>${escapeHtml(place.text)}</strong></div></div>`
          : '';
      },
    },
    series: [
      {
        type: 'map',
        map: 'world',
        aspectScale: 1,
        left: 0,
        right: 0,
        top: 0,
        bottom: 0,
        selectedMode: false,
        itemStyle: { areaColor: theme.land, borderColor: theme.raised, borderWidth: 0.6 },
        label: { show: false },
        emphasis: { label: { show: false }, itemStyle: { areaColor: theme.land, borderColor: theme.beam, borderWidth: 1 } },
        data: model.places.map(place => {
          const color = mix(theme.wash, theme.beam, 0.25 + 0.75 * Math.sqrt(place.fraction / (highest || 1)));
          return { name: place.code, itemStyle: { areaColor: color }, emphasis: { itemStyle: { areaColor: color } } };
        }),
      },
    ],
  };
};
