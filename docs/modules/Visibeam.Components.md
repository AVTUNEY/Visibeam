# Visibeam.Components

**Purpose.** The design system: tokens, controls, figures, charts, feedback, and formatting of numbers and dates. No data access, no texts.

**Depends on.** `Visibeam.Domain`.

| Folder | Holds |
|---|---|
| `wwwroot/css` | `tokens.css` (fonts, colour, size, space, both themes) and `base.css` |
| `Controls` | Button, field, checkbox, menu, choice, search, pager, icon |
| `Figures` | `VbReadout` (headline figure), `VbRankList` (list with shares as beam lines), `VbTable` (fixed columns, some hidden on small screens), `VbWideTable` (any number of columns, scrolls sideways), `VbDataTable` (typed rows with sorting and shares) |
| `Charts` | `VbSparkline` in plain SVG. `VbSeriesChart` with notes as `ChartMarker`, `VbWorldMap`: typed models in, ECharts out, through `ChartScript` |
| `Marks` | Flags and product marks: `Mark` finds one for a value, `VbMark` draws it |
| `Feedback` | Notice, placeholder |
| `Formatting` | `ReportFormat` for one culture and time zone; `NiceScale` for axes |
| `Assets` | TypeScript for charts and overlays. `npm run build` writes `wwwroot/js`, which is committed |

**Invariants.** Values reach a chart already formatted, so the page, the chart and its table cannot disagree. Menus and dialogs open in the
browser without the server (ADR-0007). Every component is shown in all its states at `/design` in development.

`wwwroot/js/world.json` is Natural Earth 1:110m (public domain) in the Equal Earth projection, keyed by ISO country code.
