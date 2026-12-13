# Visibeam.Components

**Purpose.** The design system: tokens, controls, figures, charts, feedback, and formatting of numbers and dates. No data access, no texts.

**Depends on.** `Visibeam.Domain`.

| Folder | Holds |
|---|---|
| `wwwroot/css` | `tokens.css` (fonts, colour, size, space, both themes) and `base.css` |
| `Codes` | `VbQrCode` draws a text of up to 666 bytes as a QR code in SVG, always dark on white. Byte mode, correction level M, versions 1 to 20 |
| `Charts` | `VbSparkline` in plain SVG, `VbHourGrid` (weekday by hour), `VbStepBars` (a funnel) and `VbJourney` (columns of steps, linked by curves) in plain HTML. `VbSeriesChart` with notes as `ChartMarker`, `VbWorldMap`: typed models in, ECharts out, through `ChartScript` |
| `Arranging` | `VbArrange`: cards in rows of twelve columns, moved by dragging or by keyboard and announced; `IsFixed` shows them without controls |
| `Controls` | Button, field, checkbox, menu, choice, search, pager, icon, text to copy, chosen values as removable tokens (`VbTokens`). `VbVisibility` tells a page when its tab is hidden |
| `Figures` | `VbReadout` (headline figure), `VbRankList` (list with shares as beam lines), `VbTable` (fixed columns, some hidden on small screens), `VbWideTable` (any number of columns, scrolls sideways), `VbDataTable` (typed rows with sorting and shares), `VbTintTable` (cells tinted by their share) |
| `Marks` | Flags and product marks: `Mark` finds one for a value, `VbMark` draws it |
| `Feedback` | Notice, placeholder |
| `Recording` | `VbReplay` (player with time line, speed, idle time and what happened) and `VbPageHeat` (clicks or depth over the picture of a page). Both show recorded content only inside `/replay-stage` (ADR-0014); `Assets/src/replay/safety.ts` holds the list of what may be rebuilt |
| `Formatting` | `ReportFormat` for one culture and time zone; `NiceScale` for axes |
| `Assets` | TypeScript for charts and overlays. `npm run build` writes `wwwroot/js`, which is committed |

**Invariants.** Values reach a chart already formatted, so the page, the chart and its table cannot disagree. Menus and dialogs open in the
browser without the server (ADR-0007). Every component is shown in all its states at `/design` in development.

`wwwroot/js/world.json` is Natural Earth 1:110m (public domain) in the Equal Earth projection, keyed by ISO country code.
