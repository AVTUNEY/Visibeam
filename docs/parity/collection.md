# Collection

How traffic gets in: tracker, payloads, enrichment and visitor identity.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| C1 | Page view on load, with URL, referrer, title, language, screen and hostname | `tracker/index.ts` | M1 | planned |
| C2 | Single-page navigation: pushState, replaceState, popstate; hash-only popstate is not a view; the same URL twice is not a view | `tracker/index.ts`, `popstate*.test.ts` | M1 | planned |
| C3 | Option: switch automatic tracking off | `data-auto-track` | M1 | planned |
| C4 | Option: switch automatic page views off but keep click events | `data-auto-pageview` | M1 | planned |
| C5 | Option: respect Do Not Track | `data-do-not-track` | M1 | planned |
| C6 | Option: hostname allowlist | `data-domains` | M1 | planned |
| C7 | Options: drop the query string, drop the hash | `data-exclude-search`, `data-exclude-hash` | M1 | planned |
| C8 | Option: tag every event | `data-tag` | M1 | planned |
| C9 | Option: before-send hook that edits or cancels a payload, sync or async; same-tab link clicks wait for an async hook | `data-before-send` | M1 | planned |
| C10 | Option: distinct ID set on the script | `data-distinct-id` | M1 | planned |
| C11 | Option: client salt and salt rotation, mixed into the server salt, honoured only when the server allows it | `data-salt`, `data-salt-rotation`, `lib/collection-session.ts` | M1 | planned |
| C12 | Options: collector host and fetch credentials; configuration through a global object instead of attributes | `data-host-url`, `data-fetch-credentials`, `referenceConfig` | M1 | planned |
| C13 | Visitor opt-out through local storage; collector can tell a page to stop sending | `tracker/index.ts` (`reference.disabled`, `disabled`) | M1 | planned |
| C14 | Custom events by function call and by HTML attributes, with properties | `track()`, `data-reference-event-*` | M1 | planned |
| C15 | Typed properties: text, number, boolean, date, list; nested objects flattened with dots; depth, size and range limits | `lib/data.ts`, `api/send/request-schema.ts` | M1 | partial |
| C16 | Identify a visitor with a distinct ID and session properties; the last value of a property wins | `identify()`, `sessions/saveSessionData.ts` | M1 | partial |
| C17 | Keep the anonymous session when a visitor identifies, unless another identity already owns it | `sessions/tryClaimAnonymousSession.ts` | M1 | partial |
| C18 | Single-event endpoint with validation messages | `api/send/route.ts` | M1 | partial |
| C19 | Batch endpoint: up to 500 events, errors reported per item | `api/batch/route.ts` | M1 | partial |
| C20 | Explicit time, IP, user agent, browser, OS and device for server-side and historical events | `api/send/request-schema.ts` | M1 | partial |
| C21 | Browser, OS and device detection; laptop and desktop split by screen width | `lib/detect.ts` | M1 | partial |
| C22 | Country, region and city from CDN headers or a local GeoLite2 database | `lib/detect.ts` | M1 | partial |
| C23 | Client IP behind proxies: known headers, `Forwarded`, trusted proxy ranges, custom header | `lib/ip.ts` | M1 | partial |
| C24 | Bot filtering by user agent, can be switched off | `api/send/route.ts` | M1 | partial |
| C25 | Block IP addresses, ranges and network operators (ASN) | `lib/detect.ts` | M1 (IP), M6 (ASN, per site) | planned |
| C26 | UTM parameters and click IDs (Google, Meta, Microsoft, TikTok, LinkedIn, X) | `api/send/route.ts` | M1 | partial |
| C27 | Self-referrals are never stored as a referrer; `www.` is ignored | `api/send/route.ts` | M1 | partial |
| C28 | Cookieless session from site, IP, user agent and a salt that rotates monthly, weekly, daily or never | `lib/crypto.ts`, `lib/collection-session.ts` | M1 | partial |
| C29 | Visits end after 30 minutes | `lib/collection-session.ts` | M1 | partial |
| C30 | Optional removal of trailing slashes from paths | `REMOVE_TRAILING_SLASH` | M1 | partial |
