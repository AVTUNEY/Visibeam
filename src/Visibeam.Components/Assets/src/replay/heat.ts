import type { PageView } from './types';

const drawnWidth = 600;
const tallest = 12_000;
const reach = 16;
const faint = 0.12;
const colours: [number, number, number][] = [
  [255, 204, 0],
  [255, 149, 0],
  [255, 59, 48],
  [175, 0, 42],
];

const colourOf = (strength: number) => {
  const place = strength * (colours.length - 1);
  const index = Math.min(Math.floor(place), colours.length - 2);
  return colours[index].map((value, channel) => value + (colours[index + 1][channel] - value) * (place - index));
};

const paint = (context: CanvasRenderingContext2D, width: number, height: number) => {
  const image = context.getImageData(0, 0, width, height);
  for (let index = 3; index < image.data.length; index += 4) {
    const strength = image.data[index] / 255;
    if (strength > 0) {
      const [red, green, blue] = colourOf(strength);
      image.data[index - 3] = red;
      image.data[index - 2] = green;
      image.data[index - 1] = blue;
      image.data[index] = Math.round(90 + strength * 140);
    }
  }
  context.putImageData(image, 0, 0);
};

export const drawSpots = (canvas: HTMLCanvasElement, view: PageView) => {
  const width = drawnWidth;
  const height = Math.max(1, Math.min(tallest, Math.round((view.height / view.width) * drawnWidth)));
  canvas.width = width;
  canvas.height = height;
  const context = canvas.getContext('2d', { willReadFrequently: true });
  if (!context || !view.spots.length) {
    return;
  }
  const most = Math.max(...view.spots.map(spot => spot.clicks));
  for (const spot of view.spots) {
    const x = ((spot.column + 0.5) / view.columns) * width;
    const y = ((spot.row + 0.5) / view.rows) * height;
    const glow = context.createRadialGradient(x, y, 0, x, y, reach);
    glow.addColorStop(0, `rgba(0,0,0,${Math.max(faint, spot.clicks / most)})`);
    glow.addColorStop(1, 'rgba(0,0,0,0)');
    context.fillStyle = glow;
    context.fillRect(x - reach, y - reach, reach * 2, reach * 2);
  }
  paint(context, width, height);
};

export const drawBands = (layer: HTMLElement, view: PageView) => {
  const step = 100 / Math.max(1, view.bands.length);
  layer.replaceChildren(
    ...view.bands.map((band, index) => {
      const element = document.createElement('div');
      element.className = 'band';
      element.style.top = `${index * step}%`;
      element.style.height = `${step}%`;
      element.style.setProperty('--share', String(band.share));
      const label = document.createElement('span');
      label.textContent = band.text;
      element.append(label);
      return element;
    }),
  );
};
