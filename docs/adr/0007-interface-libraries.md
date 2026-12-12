# ADR-0007: Interface libraries

Status: accepted (M1).

## Charts

Apache ECharts 6.1.0 (Apache-2.0), only the modules we use, SVG renderer, bundled and served by us. It sits behind `VbSeriesChart` and
`VbWorldMap`: typed parameters in, labels already formatted in C#, colours read from the design tokens. Each chart has a table alternative.

## Overlays: the platform instead of `BlazorBlueprint.Primitives`

The brief proposed `BlazorBlueprint.Primitives` 4.2.0 after a spike. The spike ran in Chromium with 80 ms of simulated latency:

| Check | Result |
|---|---|
| Menu: arrows, typeahead, focus return | Good |
| Popover: focus | Stays on the trigger. Tab walks past the content, which is rendered at the end of the page |
| Popover: time to open | 196 ms, because opening needs a server round trip |
| Dialog: focus trap | Good |
| Dialog: focus return on Escape | Lost; focus falls to the document |

The native `popover` attribute and `<dialog>` open without the server, use the top layer, close on Escape and outside clicks, trap focus in
modal dialogs, and return focus. They survive a dropped circuit. What they lack is small and ours: placement next to the trigger, arrow keys
and typeahead in menus, and lists that filter as you type (`Assets/src/overlays.ts`). Our components hide this choice, so a library could
replace it later.

## Icons

Phosphor Icons 2.1.1 (MIT), regular weight, only the glyphs in use, copied into `VbIcon`.

## Consequences

Browsers need the `popover` attribute: Chrome and Edge 116, Firefox 125, Safari 17. This concerns people who use the dashboard, not visitors.
