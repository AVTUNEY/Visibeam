import { readPage, readRecording } from './replay/reading';
import type { Moment, Order, PageView, Report } from './replay/types';

interface Happening {
  at: number;
  kind: string;
  text: string;
  link?: string;
}

interface PlayerModel {
  source: string;
  startAt: number;
  happenings: Happening[];
  words: { play: string; pause: string; click: string; input: string; ready: string; failed: string };
}

const step = 5000;
const changeMoment = 3;
const pointer = 2;
const click = 2;
const typing = 5;
const typingPause = 3000;

const clock = (time: number) => {
  const seconds = Math.floor(time / 1000);
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
};

const connect = (root: HTMLElement, onReport: (report: Report) => void) => {
  const frame = root.querySelector('iframe') as HTMLIFrameElement;
  let isReady: () => void;
  const ready = new Promise<void>(done => (isReady = done));
  const send = (order: Order) => frame.contentWindow?.postMessage(order, location.origin);
  const listen = (event: MessageEvent) => {
    if (event.source !== frame.contentWindow || event.origin !== location.origin) {
      return;
    }
    const report = event.data as Report;
    if (report.kind === 'ready') {
      isReady();
    }
    onReport(report);
  };
  addEventListener('message', listen);
  frame.src = frame.dataset.source ?? '';
  return { send, ready, dispose: () => removeEventListener('message', listen) };
};

const ownHappenings = (moments: Moment[], words: PlayerModel['words']): Happening[] => {
  const first = moments[0]?.timestamp ?? 0;
  const found: Happening[] = [];
  let typedAt = -Infinity;
  for (const { type, timestamp, data } of moments) {
    const at = timestamp - first;
    if (type === changeMoment && data?.source === pointer && data.type === click) {
      found.push({ at, kind: 'click', text: words.click });
    } else if (type === changeMoment && data?.source === typing) {
      if (at - typedAt > typingPause) {
        found.push({ at, kind: 'input', text: words.input });
      }
      typedAt = at;
    }
  }
  return found;
};

export const openPlayer = (root: HTMLElement, model: PlayerModel) => {
  const find = <T extends HTMLElement>(name: string) => root.querySelector(`[data-${name}]`) as T;
  const [play, line, time, speed, skip] = [find<HTMLButtonElement>('play'), find<HTMLInputElement>('line'), find('time'), find<HTMLSelectElement>('speed'), find<HTMLInputElement>('skip')];
  const [list, marks, message] = [find('list'), find('marks'), find('message')];
  let total = 0;
  let isPlaying = false;
  let buttons: { at: number; element: HTMLButtonElement }[] = [];

  const show = (at: number) => {
    line.value = String(Math.min(at, total));
    line.style.setProperty('--done', `${total ? (Math.min(at, total) / total) * 100 : 0}%`);
    line.setAttribute('aria-valuetext', `${clock(at)} / ${clock(total)}`);
    time.textContent = `${clock(Math.min(at, total))} / ${clock(total)}`;
    const current = buttons.filter(button => button.at <= at + 50).at(-1);
    for (const { element } of buttons) {
      element.ariaCurrent = element === current?.element ? 'true' : null;
    }
  };

  const seek = (at: number) => {
    const target = Math.max(0, Math.min(at, total));
    stage.send({ kind: 'seek', time: target });
    show(target);
  };

  const fail = () => {
    message.textContent = model.words.failed;
    root.dataset.state = 'failed';
  };

  const stage = connect(root, report => {
    if (report.kind === 'opened') {
      total = report.total;
      line.max = String(total);
      root.dataset.state = 'ready';
      message.textContent = model.words.ready;
      [play, line, speed, skip].forEach(control => (control.disabled = false));
      seek(model.startAt);
    } else if (report.kind === 'time') {
      isPlaying = report.isPlaying;
      play.dataset.playing = String(isPlaying);
      play.ariaLabel = isPlaying ? model.words.pause : model.words.play;
      show(report.time);
    } else if (report.kind === 'failed') {
      fail();
    }
  });

  const fill = (moments: Moment[]) => {
    const length = (moments.at(-1)?.timestamp ?? 0) - (moments[0]?.timestamp ?? 0);
    const all = [...model.happenings, ...ownHappenings(moments, model.words)]
      .map(item => ({ ...item, at: Math.max(0, Math.min(item.at, length)) }))
      .sort((left, right) => left.at - right.at);
    list.replaceChildren(
      ...all.map(item => {
        const row = document.createElement('li');
        const button = document.createElement('button');
        button.type = 'button';
        button.dataset.kind = item.kind;
        const at = document.createElement('time');
        at.textContent = clock(item.at);
        const text = document.createElement('span');
        text.textContent = item.text;
        button.append(at, text);
        button.addEventListener('click', () => seek(item.at));
        row.append(button);
        buttons.push({ at: item.at, element: button });
        return row;
      }),
    );
    marks.replaceChildren(
      ...all
        .filter(item => item.kind === 'error' || item.kind === 'event')
        .map(item => {
          const mark = document.createElement('i');
          mark.dataset.kind = item.kind;
          mark.style.left = `${length ? (item.at / length) * 100 : 0}%`;
          return mark;
        }),
    );
  };

  const toggle = () => stage.send({ kind: isPlaying ? 'pause' : 'play' });
  play.addEventListener('click', toggle);
  line.addEventListener('input', () => seek(Number(line.value)));
  line.addEventListener('keydown', event => {
    const moves: Record<string, number> = { ArrowLeft: -step, ArrowDown: -step, ArrowRight: step, ArrowUp: step, PageDown: -step * 6, PageUp: step * 6 };
    if (event.key === ' ') {
      event.preventDefault();
      toggle();
    } else if (moves[event.key]) {
      event.preventDefault();
      seek(Number(line.value) + moves[event.key]);
    }
  });
  speed.addEventListener('change', () => stage.send({ kind: 'speed', speed: Number(speed.value) }));
  skip.addEventListener('change', () => stage.send({ kind: 'skip', skipsIdle: skip.checked }));

  Promise.all([readRecording(model.source), stage.ready]).then(([moments]) => {
    if (moments.length < 2) {
      fail();
      return;
    }
    fill(moments);
    stage.send({ kind: 'open', moments, speed: Number(speed.value), skipsIdle: skip.checked });
  }, fail);

  return { dispose: stage.dispose };
};

export const openPage = (root: HTMLElement, model: { source: string; view: PageView; words: { failed: string; ready: string } }) => {
  const message = root.querySelector('[data-message]') as HTMLElement;
  const fail = () => {
    message.textContent = model.words.failed;
    root.dataset.state = 'failed';
  };
  let moments: Moment[] = [];
  let shown = model;
  const draw = () => stage.send({ kind: 'page', moments, view: shown.view });
  const stage = connect(root, report => {
    if (report.kind === 'opened') {
      root.dataset.state = 'ready';
      message.textContent = model.words.ready;
    } else if (report.kind === 'failed') {
      fail();
    }
  });
  const load = () =>
    Promise.all([readPage(shown.source), stage.ready]).then(([found]) => {
      moments = found;
      draw();
    }, fail);
  void load();

  return {
    update: (next: typeof model) => {
      const isSame = next.source === shown.source;
      shown = next;
      if (isSame) {
        draw();
      } else {
        void load();
      }
    },
    dispose: stage.dispose,
  };
};
