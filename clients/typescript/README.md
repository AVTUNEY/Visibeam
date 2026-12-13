# visibeam-client

Reads and changes what the dashboard shows, and sends events from a server. No dependencies; needs `fetch`.

```ts
import { createClient, createCollector, readAll } from 'visibeam-client';

const client = createClient({ address: 'https://analytics.example', key });
const overview = await client.reports.getOverview(site, { range: '7d' });

for await (const row of readAll(page => client.reports.getList(site, 'pages', { page }))) {
  console.log(row.values[0].value, row.numbers.visitors);
}

const collector = createCollector({ address: 'https://collect.example', site });
await collector.send({ name: 'signup', url, userAgent, ip });
```

Keep the key on a server: it opens everything its rights allow. A refused request throws `VisibeamError` with the status and a code. After 429 a request is
repeated; a GET or an event also after 502, 503, 504 or a broken connection. The folder `generated` is written by `scripts/build-api.sh`.
