import type { Recorder } from '../types';
import type { Delivery } from './sending';
import type { Moment } from './types';

const snapshotMoment = 2;
const flushInterval = 5000;
const mostMoments = 500;

export const createReplay = (recorder: Recorder, delivery: Delivery, onEnd: () => void) => {
  const startedAt = Date.now();
  let waiting: Moment[] = [];
  let number = 0;
  let hasEnded = false;

  const end = () => {
    hasEnded = true;
    waiting = [];
    clearInterval(timer);
    onEnd();
  };

  const flush = (isLeaving = false) => {
    if (!waiting.length || hasEnded) {
      return;
    }
    const moments = waiting;
    waiting = [];
    void delivery.content('replay', { pass: recorder.pass, number: number++ }, moments, isLeaving).then(response => {
      if (!response?.ok && !hasEnded) {
        end();
      }
    });
  };

  const timer = setInterval(() => flush(), flushInterval);

  const add = (moment: Moment) => {
    if (hasEnded) {
      return;
    }
    if (Date.now() - startedAt > recorder.longest * 1000) {
      flush();
      end();
      return;
    }
    waiting.push(moment);
    if (moment.type === snapshotMoment || waiting.length >= mostMoments) {
      flush();
    }
  };

  return { add, flush };
};
