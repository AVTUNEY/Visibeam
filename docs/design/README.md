# Design

## Idea

Quiet, roomy and exact, in the manner of Apple's own software and website (owner's decision, 2026-12-13). White cards on a light grey page, bold
tight headings, one blue, round controls. The numbers are the loudest thing on the page. We follow the manner; we do not use Apple's logos, icons,
pictures or font files.

## Type

`--words` asks for the system font first, which is San Francisco on Apple devices, then Inter for Latin and FiraGO for Georgian, both SIL OFL 1.1
and served by us. San Francisco itself may not be shipped. No request leaves the installation.

| Use | Size | Weight |
|---|---|---|
| Page title | `--size-6`, 30 to 44 | 600, `--tight` |
| Section title | `--size-5`, 22 to 28 | 600, `--tight` |
| Headline figure | `--size-figure`, 26 to 38 | 600 |
| Card title, body | `--size-3`, 16 | 600, 400 |
| Tables, controls | `--size-2`, 14 | 400, 500 |
| Column heads, axes | `--size-1`, 12 | 400 |

Georgian text is never upper-cased and never letter-spaced: `--tight` is zero for it. Tables and figures use tabular numbers.

## Colour

| Token | Light | Dark | For |
|---|---|---|---|
| `--ground` | `#f5f5f7` | `#000000` | Page |
| `--raised` | `#ffffff` | `#1c1c1e` | Cards, menus, inputs |
| `--sunk` | `#ebebf0` | `#2c2c2e` | Plain buttons, switches, search |
| `--ink`, `--ink-2`, `--ink-3` | `#1d1d1f`, `#515154`, `#6e6e73` | `#f5f5f7`, `#c7c7cc`, `#98989d` | Text, secondary, labels |
| `--rule`, `--rule-2` | `#e3e3e8`, `#86868b` | `#38383a`, `#7c7c80` | Hairline, edge of an input |
| `--beam`, `--beam-wash` | `#0071e3`, `#e4f0fd` | `#2997ff`, `#12304f` | Charts, and the bar behind a row |
| `--link` | `#0066cc` | `#2997ff` | Text that can be clicked |
| `--fill`, `--on-fill` | `#0071e3`, `#ffffff` | the same | The one important button, the row under the pointer in a menu |
| `--alarm` | `#d70015` | `#ff6961` | Errors, with icon and text |

Text reaches 4.5 to 1 on every ground it stands on, the edge of an input 3 to 1; the browser tests check both themes. A workspace's brand colour
replaces `--beam` and `--beam-wash` only (ADR-0017). Change is shown with an arrow, a sign and words, never with green and red, because more visitors is not always good.
Green marks only that somebody is here now, orange only a note on a chart.

## Flags and marks

Flags mark countries, regions and cities, in their own colours. Browsers, systems, devices, channels and known referrers carry a one-colour mark.
A mark always stands beside its name, never instead of it. Languages get no flag, because a language is not a country.

## Layout

- Everything that holds data is a card: `--raised`, `--corner-card`, `--inside` as padding, no border and no shadow. Section titles stand on the page
  above their cards. `Question` does this for a section, `.card` for anything else. No card inside a card.
- Headline figures and the chart they explain share one card. The chosen figure has a grey ground and a blue label.
- One measure: 4 pixels. Page gutter 16 on phones, 32 from 720, at most 1400 wide.
- The bar at the top stays in place, translucent. Only it, menus, dialogs and readings may blur or cast a shadow.
- Navigation has two steps: a dark pill chooses the group, a line of words the report.

## Controls

- Buttons are pills. One blue button in a view at most, grey for the rest, blue text for the quiet ones. They give a little when pressed.
- `VbChoice` is the segmented switch, for two to seven views of the same thing. It scrolls sideways when it has no room.
- Inputs have 12 pixel corners and a blue ring when focused. Menus mark the current item with a tick and the one under the pointer with blue.

## Charts

- One blue line that fades to nothing below it, values on the right, dashed guides at the labelled dates, rounded ends. Curves never rise above or
  fall below the values they join.
- The period before is dotted grey; a bucket that is still running is dashed. Both are named in the key, so colour is never alone.
- A list shows the share of a row as a light blue bar behind it.

## Motion

160 ms for state, 220 ms for overlays, and only where it shows what changed. With reduced motion nothing moves.

## Writing

Sentence case. Say what it is, not what it does for you. An empty state gives the next step. An error says what happened and what to try.

## States of every page

Loading keeps the final geometry, so nothing shifts. Empty explains and offers the next step. Error keeps everything that did load. Partial says
which part of the period is still running. No permission looks the same as not found.
