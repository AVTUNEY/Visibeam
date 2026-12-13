import { chromium } from '@playwright/test';
import { Collector, Pages } from './tracker/server.ts';

const seconds = 10;
const slowdown = Number(process.argv[2] ?? 1);
const rounds = Number(process.argv[3] ?? 3);
const recorder = { replay: true, heatmap: true, strict: true, longest: 600, leftOut: '' };
const rows = Array.from({ length: 1500 }, (_, index) => `<li class="row"><b>Row ${index}</b> <span>value ${index}</span></li>`).join('');
const busyPage = `<style>.row { padding: 4px; border-bottom: 1px solid #ddd } .on { color: #07c }</style><h1>Busy page</h1><input id="typed"><ul>${rows}</ul>
  <script>const cells = [...document.querySelectorAll('span')]; let turn = 0; setInterval(() => { for (let index = 0; index < 50; index++) { const cell = cells[(turn * 50 + index) % cells.length]; cell.textContent = 'value ' + turn; cell.classList.toggle('on'); } turn++; }, 100)</script>`;

const measure = async (name: string, tracks: boolean, invitation?: object) => {
  const [collector, site] = [new Collector(), new Pages()];
  await Promise.all([collector.start(), site.start()]);
  collector.recorder = invitation;
  collector.wantsPage = true;
  const script = tracks ? `<script defer src="${collector.address}/beam.js" data-site="site-1"></script>` : '';
  site.render = () => `<!doctype html><html><head><title>Busy</title>${script}</head><body>${busyPage}</body></html>`;
  const browser = await chromium.launch();
  const page = await browser.newPage();
  const session = await page.context().newCDPSession(page);
  await session.send('Performance.enable');
  await session.send('Emulation.setCPUThrottlingRate', { rate: slowdown });
  await page.addInitScript(() => {
    (window as any).longest = 0;
    new PerformanceObserver(list => list.getEntries().forEach(entry => ((window as any).longest = Math.max((window as any).longest, entry.duration)))).observe({ type: 'longtask', buffered: true });
  });
  await page.goto(site.address);
  for (let step = 0; step < seconds * 10; step++) {
    await page.mouse.move(100 + step * 3, 100 + (step % 50) * 5);
    if (step % 10 === 0) {
      await page.mouse.wheel(0, 200);
      await page.mouse.click(200, 300);
    }
    await page.waitForTimeout(100);
  }
  const { metrics } = await session.send('Performance.getMetrics');
  const value = (metric: string) => metrics.find(item => item.name === metric)?.value ?? 0;
  const longest = await page.evaluate(() => (window as any).longest);
  await browser.close();
  const sent = collector.recorded.reduce((total, item) => total + item.bytes, 0);
  console.log(`${name}: main thread ${Math.round(value('TaskDuration') * 1000)} ms, scripts ${Math.round(value('ScriptDuration') * 1000)} ms, longest task ${Math.round(longest)} ms, sent ${(sent / 1024).toFixed(1)} KB in ${collector.recorded.length} requests`);
  collector.stop();
  site.stop();
};

for (let round = 0; round < rounds; round++) {
  await measure('no tracker', false);
  await measure('tracker', true);
  await measure('heatmap', true, { ...recorder, replay: false });
  await measure('replay and heatmap', true, recorder);
}
