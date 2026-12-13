import { createClient, createCollector, readAll, VisibeamError, type VisibeamClient } from '../../../clients/typescript/src/index.ts';
import { collector, expect, owner, test } from './support';

const address = process.env.BASE_URL ?? 'http://localhost:5180';
const userAgent = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15';

test.use({ storageState: owner.state });

let client: VisibeamClient;
let key = '';

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/settings');
  await page.getByLabel('Name of the key').fill('Client');
  await page.locator('#key-rights').selectOption('change');
  for (const workspace of await page.locator('input[name="Draft.Workspaces"]').all()) {
    await workspace.check();
  }
  await page.getByRole('button', { name: 'Create key' }).click();
  key = (await page.locator('#new-key').textContent())!;
  client = createClient({ address, key });
  await page.close();
});

test('the client sets up a site, sends events and reads them', async () => {
  const [workspace] = (await client.workspaces.listWorkspaces()).items;
  const site = await client.sites.createSite(workspace!.id, { name: 'Client shop', domain: 'client.example' });
  const goal = await client.goals.createGoal(site.id, { name: 'Bought', step: { kind: 'event', value: 'purchase' } });
  const events = createCollector({ address: collector, site: site.id });
  const seen = { userAgent, ip: '203.0.113.9', url: 'https://client.example/checkout' };

  await expect.poll(() => events.send({ ...seen, kind: 'view' }).then(result => result.status, (error: VisibeamError) => error.code)).toBe('stored');
  const purchase = { ...seen, id: crypto.randomUUID(), name: 'purchase', properties: { revenue: 49.9, currency: 'EUR', plan: 'pro & more' } };
  expect(await events.send(purchase)).toMatchObject({ status: 'stored' });
  expect(await events.sendAll([purchase, { userAgent }])).toMatchObject({ received: 2, accepted: 1, problems: [{ index: 1, response: { code: 'name_required' } }] });

  const today = { range: 'today' };
  expect((await client.reports.getOverview(site.id, today)).now).toMatchObject({ visitors: 1, views: 1 });
  expect((await client.events.getEventTotals(site.id, today)).now.events).toBe(1);
  expect((await client.goals.getGoalNumbers(site.id, goal.id, today)).now.converted).toBe(1);
  expect((await client.revenue.getRevenue(site.id, today)).now!.amount).toBe('49.90');
  expect((await client.reports.getOverview(site.id, { ...today, p: ['event:text:is:plan:pro%20%26%20more'] })).now.visitors).toBe(1);

  const paths = [];
  for await (const row of readAll(page => client.reports.getList(site.id, 'pages', { ...today, page, limit: 1 }))) {
    paths.push(row.values[0]!.value);
  }
  expect(paths).toEqual(['/checkout']);

  await client.sites.deleteSite(site.id, { name: 'Client shop' });
  await expect(client.sites.getSite(site.id)).rejects.toMatchObject({ status: 404, code: 'notFound' });
});

test('a refused request says why', async () => {
  const [workspace] = (await client.workspaces.listWorkspaces()).items;
  await expect(client.sites.createSite(workspace!.id, { name: '', domain: 'a.example' })).rejects.toMatchObject({ status: 400, code: 'nameRequired' });
  await expect(createClient({ address, key: 'key_unknown' }).workspaces.getMe()).rejects.toMatchObject({ status: 401, code: 'invalidKey' });
});

test('requests are repeated only when that is safe', async () => {
  const asked = async (method: 'GET' | 'POST', status: number) => {
    let attempts = 0;
    const failing = createClient({
      address,
      key,
      mostAttempts: 3,
      fetch: async () => {
        attempts++;
        return new Response('{}', { status, headers: { 'Retry-After': '0' } });
      },
    });
    const call = method === 'GET' ? failing.workspaces.listWorkspaces() : failing.boards.createBoard(crypto.randomUUID(), { name: 'A' });
    await expect(call).rejects.toBeInstanceOf(VisibeamError);
    return attempts;
  };
  expect([await asked('GET', 503), await asked('GET', 429), await asked('GET', 500), await asked('POST', 503), await asked('POST', 429)]).toEqual([3, 3, 1, 1, 3]);
});
