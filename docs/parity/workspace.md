# Workspace

Boards, sharing and the life of a site.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| W1 | Sites: create, rename, change domain, delete | `api/websites`, `queries/prisma/website.ts` | M1 (create), M2 (rest) | done |
| W2 | Tracking code with copy button | `websites/[websiteId]/settings` | M1 | done |
| W3 | Reset a site's data | `api/websites/[websiteId]/reset` | M2 | done |
| W4 | Transfer a site between a person and a team | `api/websites/[websiteId]/transfer` | M6 | done |
| W5 | Boards: create, describe, edit, delete | `queries/prisma/board.ts`, `(main)/boards` | M4 | planned |
| W6 | Board editor: rows and columns, drag and drop, resize | `(main)/boards/[boardId]/BoardEdit*` | M4 | planned |
| W7 | Board components: headline numbers, charts, tables, map, weekly traffic, realtime, goal, funnel, UTM, revenue, event properties, text | `(main)/boards/boardComponentRegistry.tsx` | M4 | planned |
| W8 | Boards bound to a site, link or pixel, or mixing several | `lib/boardComponentCompatibility.ts` | M4 | planned |
| W9 | Clone a board | `api/boards/[boardId]/clone` | M4 | planned |
| W10 | Personal dashboard and its editor | `api/dashboard`, `(main)/dashboard` | M4 | planned |
| W11 | Annotations on charts: all-day or timed, edit, delete | `queries/prisma/annotation.ts` | M2 | done |
| W12 | Share links for sites, boards, links and pixels, several per item, with a name and slug | `queries/prisma/share.ts`, `api/share` | M4 | planned |
| W13 | Choose which sections a share shows | `permissions/share.ts` | M4 | planned |
| W14 | Allow or forbid filtering in a share; fix its theme | `lib/share.ts` | M4 | planned |
| W15 | Shares never show other sites, and board shares never show individual visitors | `permissions/share.ts` | M4 | planned |
| W16 | Owner's logo on share pages. Logo, colour and domain exist and are used in the dashboard and in email; share pages have to ask `WorkspaceBrands` | `share/[slug]/ShareBranding.tsx` | M6 | partial |
| W17 | CSV export in one archive, protected against spreadsheet formulas | `api/websites/[websiteId]/export` | M2 | done |
| W18 | Download a table or property data as CSV | `components/input/DownloadButton.tsx` | M2 | partial |
| W19 | Embedding share pages in allowed sites | `ALLOWED_FRAME_URLS` | M4 | planned |
| W20 | Switch between personal and team areas | `components/input/NavButton.tsx`, `LAST_TEAM_CONFIG` | M1 (switch), M6 (teams) | done |
