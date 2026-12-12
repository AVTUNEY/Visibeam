# Growth

Campaigns, money, links and pixels.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| G1 | UTM source, medium, campaign, content and term by views | `utm/getUTM.ts`, `api/websites/[websiteId]/utm/metrics` | M3 | planned |
| G2 | Revenue from any event that carries an amount and a currency | `events/saveRevenue.ts` | M1 (stored), M3 (reports) | planned |
| G3 | Revenue totals: sum, orders, average, buyers, revenue per visitor | `revenue/getRevenueStats.ts` | M3 | planned |
| G4 | Revenue over time by event | `revenue/getRevenueChart.ts` | M3 | planned |
| G5 | Revenue by referrer, channel, country, region and other dimensions | `revenue/getRevenueMetrics.ts` | M3 | planned |
| G6 | Sessions that bought, with amounts | `revenue/getRevenueSessions.ts` | M3 | planned |
| G7 | Several currencies, reported one at a time, with a default | `revenue/*`, `CURRENCIES` | M3 | planned |
| G8 | Attribution of a page or event to referrer, paid ads and UTM, first click or last click | `attribution/getAttribution.ts` | M3 | planned |
| G9 | Tracked links: name, destination, short slug; redirect records the click | `(collect)/q/[slug]`, `queries/prisma/link.ts` | M3 | planned |
| G10 | Link report with the site analytics set | `(main)/links/[linkId]` | M3 | planned |
| G11 | Tracking pixels: name, slug; image request records the view | `(collect)/p/[slug]`, `queries/prisma/pixel.ts` | M3 | planned |
| G12 | Pixel report with the site analytics set | `(main)/pixels/[pixelId]` | M3 | planned |
| G13 | Link and pixel lists with sparklines | `api/links/charts`, `api/pixels/charts` | M3 | planned |
| G14 | Paid-ad recognition from click IDs and parameters | `PAID_AD_PARAMS` | M1 | planned |
| G15 | Google Ads page. The reference has only the interface; ours works against a fake provider behind an integration interface | `websites/[websiteId]/google-ads` | M7 | planned |
| G16 | Search Console page. The same | `websites/[websiteId]/search-console` | M7 | planned |
