import { Replayer } from '@rrweb/replay';
import { drawBands, drawSpots } from './replay/heat';
import { makeSafe } from './replay/safety';
import type { Moment, Order, PageView, Report } from './replay/types';

const reportInterval = 200;
const idleAfter = 4000;
const root = document.getElementById('stage') as HTMLElement;
const quiet = ['img, video, canvas, audio, div[hidden] { background: rgba(120, 120, 128, 0.16); }', '[data-left-out] { background: repeating-linear-gradient(45deg, rgba(120, 120, 128, 0.32) 0 6px, transparent 6px 12px) !important; min-width: 24px; min-height: 12px; }'];

let replayer: Replayer | undefined;
let size = { width: 1, height: 1 };
let isPlaying = false;
let isPage = false;
let timer = 0;

const tell = (report: Report) => parent.postMessage(report, location.origin);

const fit = () => {
  const scale = isPage ? innerWidth / size.width : Math.min(innerWidth / size.width, innerHeight / size.height, 1.5);
  root.style.width = `${size.width}px`;
  root.style.height = `${size.height}px`;
  root.style.transform = `scale(${scale})`;
  root.style.left = `${Math.max(0, (innerWidth - size.width * scale) / 2)}px`;
  document.body.style.height = isPage ? `${size.height * scale}px` : '100%';
};

const clear = () => {
  clearInterval(timer);
  replayer?.destroy();
  replayer = undefined;
  isPlaying = false;
  root.replaceChildren();
};

const create = (moments: Moment[], speed: number, skipsIdle: boolean) => {
  const created = new Replayer(moments as never, {
    root,
    speed,
    skipInactive: skipsIdle,
    inactivePeriodThreshold: idleAfter,
    showWarning: false,
    showDebug: false,
    triggerFocus: false,
    UNSAFE_replayCanvas: false,
    mouseTail: { strokeStyle: '#0071e3', lineWidth: 2 },
    insertStyleRules: quiet,
  });
  created.iframe.inert = true;
  created.iframe.tabIndex = -1;
  created.iframe.setAttribute('aria-hidden', 'true');
  return created;
};

const now = () => Math.max(0, replayer?.getCurrentTime() ?? 0);

const open = (order: Extract<Order, { kind: 'open' }>) => {
  clear();
  isPage = false;
  const moments = makeSafe(order.moments);
  replayer = create(moments, order.speed, order.skipsIdle);
  const report = () => tell({ kind: 'time', time: now(), isPlaying });
  replayer.on('resize', dimension => {
    size = dimension as typeof size;
    fit();
  });
  for (const [name, plays] of [['start', true], ['resume', true], ['pause', false], ['finish', false]] as const) {
    replayer.on(name, () => {
      isPlaying = plays;
      report();
    });
  }
  timer = window.setInterval(() => isPlaying && report(), reportInterval);
  replayer.pause(0);
  tell({ kind: 'opened', total: replayer.getMetaData().totalTime });
};

const showPage = (moments: Moment[], view: PageView) => {
  clear();
  isPage = true;
  replayer = create(makeSafe(moments, true), 1, false);
  replayer.pause(moments.length);
  size = { width: view.width, height: view.height };
  replayer.iframe.style.display = 'inherit';
  replayer.iframe.width = String(view.width);
  replayer.iframe.height = String(view.height);
  root.querySelectorAll('.replayer-mouse, .replayer-mouse-tail').forEach(element => element.remove());
  const layer = document.createElement('div');
  layer.className = 'layer';
  if (view.bands.length) {
    drawBands(layer, view);
  } else {
    const canvas = document.createElement('canvas');
    drawSpots(canvas, view);
    layer.append(canvas);
  }
  root.append(layer);
  fit();
  tell({ kind: 'opened', total: 0 });
};

const follow = (order: Order) => {
  switch (order.kind) {
    case 'open':
      return open(order);
    case 'page':
      return showPage(order.moments, order.view);
    case 'play':
      return replayer?.play(now() >= replayer.getMetaData().totalTime ? 0 : now());
    case 'pause':
      return replayer?.pause(now());
    case 'seek':
      return isPlaying ? replayer?.play(order.time) : replayer?.pause(order.time);
    case 'speed':
      return replayer?.setConfig({ speed: order.speed });
    case 'skip':
      return replayer?.setConfig({ skipInactive: order.skipsIdle });
  }
};

addEventListener('message', event => {
  if (event.source !== parent || event.origin !== location.origin) {
    return;
  }
  try {
    follow(event.data as Order);
  } catch {
    tell({ kind: 'failed' });
  }
});
addEventListener('resize', fit);
tell({ kind: 'ready' });
