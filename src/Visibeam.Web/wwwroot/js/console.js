const panel = document.querySelector('[data-console]');
const rows = document.querySelector('#console-answers ~ * tbody');
const passOn = window.fetch.bind(window);

const tell = cells => {
  rows.querySelector('[data-waiting]')?.remove();
  const row = document.createElement('tr');
  row.append(...cells.map(text => {
    const cell = document.createElement('td');
    cell.textContent = text;
    return cell;
  }));
  rows.prepend(row);
};

const kindOf = body => {
  try {
    const sent = JSON.parse(body);
    return sent.site && sent.kind ? [sent.kind, sent.name].filter(Boolean).join(': ') : undefined;
  } catch {
    return undefined;
  }
};

window.fetch = async (address, options) => {
  const kind = typeof options?.body === 'string' ? kindOf(options.body) : undefined;
  if (!kind) {
    return passOn(address, options);
  }

  const moment = new Date().toLocaleTimeString(document.documentElement.lang);
  try {
    const response = await passOn(address, options);
    tell([moment, kind, String(response.status), await response.clone().text()]);
    return response;
  } catch (failure) {
    tell([moment, kind, '', panel.dataset.silent]);
    throw failure;
  }
};

const samples = {
  view: tracker => tracker.view({ url: '/console/page?from=console', title: 'Console page' }),
  event: tracker => tracker.track('console-click', { colour: 'blue', price: 9.5, gift: true, tags: ['new', 'sale'], due: '2026-03-10' }),
  identify: tracker => tracker.identify('console-visitor', { plan: 'pro', seats: 3 }),
  revenue: tracker => tracker.track('console-purchase', { revenue: 49.9, currency: 'EUR' }),
  error: tracker => tracker.report(new Error('An error from the console'), { tags: { source: 'console' } }),
  vitals: tracker => tracker._.submit('vitals', { vitals: { lcp: 1800, inp: 120, cls: 0.05, fcp: 900, ttfb: 200 } }),
};

panel.addEventListener('click', event => {
  const sample = samples[event.target.closest('[data-sends]')?.dataset.sends];
  const tracker = window[panel.dataset.console];
  if (sample && tracker) {
    sample(tracker);
  } else if (sample) {
    tell([new Date().toLocaleTimeString(document.documentElement.lang), '', '', panel.dataset.silent]);
  }
});
