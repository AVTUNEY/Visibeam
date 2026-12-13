import { record } from '@rrweb/record';
import { findParts } from '../parts';
import type { Parts, Recorder } from '../types';
import { createCleaner, fill, hide } from './cleaning';
import { measure, watchInteractions } from './interactions';
import { selectorOf, typedText } from './left-out';
import { createReplay } from './replay';
import { createDelivery } from './sending';
import type { Moment } from './types';

const busyTime = 2000;
const placeMoment = 4;
const snapshotMoment = 2;

const whenIdle = (run: () => void) => {
  const start = () => (typeof requestIdleCallback === 'function' ? requestIdleCallback(run, { timeout: busyTime }) : setTimeout(run, 1));
  if (document.readyState === 'complete') {
    start();
  } else {
    addEventListener('load', start, { once: true });
  }
};

const start = (parts: Parts, first: Recorder, leftOut: string) => {
  const delivery = createDelivery(parts);
  const clean = createCleaner(first.strict, leftOut, id => record.mirror.getNode(id));
  let wantsPage: Recorder | undefined;
  let page: Moment[] = [];
  let stop: (() => void) | undefined;

  const replay = first.replay ? createReplay(first, delivery, () => stopRecording()) : undefined;

  const stopRecording = () => {
    stop?.();
    stop = undefined;
  };

  const keepForPage = (moment: Moment) => {
    if (!wantsPage || (moment.type !== placeMoment && moment.type !== snapshotMoment)) {
      return;
    }
    page = moment.type === placeMoment ? [moment] : [...page, moment];
    if (moment.type === snapshotMoment && page.length > 1) {
      void delivery.content('page', { pass: wantsPage.pass, ...measure() }, page, false);
      wantsPage = undefined;
    }
  };

  const begin = () => {
    stop = record({
      emit: event => {
        const moment = clean(event as unknown as Moment);
        if (moment) {
          keepForPage(moment);
          replay?.add(moment);
        }
      },
      blockSelector: leftOut,
      maskInputOptions: { input: true, textarea: true, select: true } as object,
      maskInputFn: fill,
      maskTextSelector: first.strict ? '*' : typedText,
      maskTextFn: hide,
      inlineStylesheet: true,
      slimDOMOptions: 'all',
      recordCanvas: false,
      recordCrossOriginIframes: false,
      inlineImages: false,
      collectFonts: false,
      sampling: { mousemove: 100, scroll: 200, input: 'last' },
    }) as (() => void) | undefined;
  };

  const sendPage = (recorder: Recorder) => {
    wantsPage = recorder;
    if (stop) {
      record.takeFullSnapshot();
    } else {
      begin();
      stopRecording();
    }
  };

  const interactions = watchInteractions(parts, leftOut, delivery, sendPage);
  if (replay) {
    begin();
  }

  const leave = () => {
    replay?.flush(true);
    interactions.flush(true);
  };
  document.addEventListener('visibilitychange', () => document.visibilityState === 'hidden' && leave());
  addEventListener('pagehide', leave);
  parts.onRecorder = () => interactions.onView();
};

const parts = findParts();
if (parts?.recorder) {
  parts.onRecorder = () => undefined;
  whenIdle(() => {
    const { recorder } = parts;
    const leftOut = recorder && selectorOf(recorder.leftOut);
    if (recorder && leftOut) {
      start(parts, recorder, leftOut);
    }
  });
}
