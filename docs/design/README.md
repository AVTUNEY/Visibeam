# Design

## Idea

A measuring instrument you can read like a well-set page. Calm ground, dark ink, hairlines, and one colour that means "this is what you
are looking at". If a screenshot could belong to any admin template, it is not finished.

## The beam

One fine line in the accent colour. It marks the thing under attention and connects it to its evidence:

- The chosen headline figure sends a beam down into the chart that explains it; the chart draws that figure in the beam colour.
- The pointer moves a vertical beam through the chart, and the reading sits at its head.
- In a list, each row rests on a hairline; the beam covers the part of the hairline that is the row's share. No filled bars.
- The current section in the navigation and the focused control are marked by the same line.

A view has one beam colour. Comparison, history and everything else is ink. No glow, gradient, blur or shadow pretending to be light.

## Type

| Role | Face | Why |
|---|---|---|
| Words | FiraGO 400, 500, 600 | One family draws Latin and Georgian with the same hand, with true tabular figures. Georgian is not a fallback |
| Figures | Source Serif 4, light, display size | Headline numbers read like an almanac, and digits need no translation |

Both are SIL OFL 1.1, subset and served by us; no request leaves the installation. Georgian text is never upper-cased and never
letter-spaced. Sizes: 12, 13, 15 (body), 18, 24, and 34 to 52 for figures. Tables and axes use tabular figures.

## Colour

Neutrals lean to the green of mineral paper, so the accent looks warmer than it is. The accent is 633 nanometres, the red-orange of the
helium-neon laser that instrument makers align with. Contrast on the ground, measured:

| Token | Light | | Dark | |
|---|---|---|---|---|
| `--ground` | `#f1f5f3` | | `#0d1517` | |
| `--raised` overlays, inputs | `#fbfcfb` | | `#151f21` | |
| `--ink` text | `#172426` | 14.5 | `#e3eae7` | 15.1 |
| `--ink-2` secondary | `#465254` | 7.4 | `#a9b4b2` | 8.7 |
| `--ink-3` labels | `#636e70` | 4.8 | `#869292` | 5.8 |
| `--rule` hairline, `--rule-2` control edge | `#d1d7d5`, `#848f8e` | 3.0 | `#2b3537`, `#5f6c6d` | 3.4 |
| `--beam` | `#c93c0e` | 4.6 | `#fa8048` | 7.3 |
| `--beam-wash` | `#f9e0d8` | | `#3e2319` | |
| `--land` map without data | `#e1e7e4` | | `#1c282a` | |
| `--alarm` errors, with icon and text | `#b4144e` | 6.1 | `#ef869b` | 7.5 |

Dark is its own design: a darkroom, with a lighter, less saturated beam and weaker hairlines. A workspace's brand colour replaces `--beam`
only, and is adjusted until it reaches 4.5 to 1. Change is shown with an arrow, a sign and words, never with green and red, because more
visitors is not always good.

## Flags and marks

Flags mark countries, regions and cities, in their own colours. Browsers, systems, devices, channels and known referrers carry a one-colour mark
in secondary ink, so they help the eye find a row without competing with the beam. A mark always stands beside its name, never instead of it.
Languages get no flag, because a language is not a country. What has no mark gets a general one for its kind.

## Layout

- No cards. Sections are separated by space and a rule; the question a section answers stands in the left margin, the evidence to its right.
- Navigation follows questions: what is happening, where visitors come from, what they do, whether they convert, whether they return,
  what is broken. A section appears when it is built.
- One measure: 4 pixels. Page gutter 16 on phones, 32 from 720, at most 1560 wide; wider screens get margins, not longer lines.
- Corners are 2 pixels. Only overlays cast a shadow.

## Motion

120 ms for state, 200 ms for overlays, ease-out, and only where it shows what changed. With reduced motion nothing moves.

## Writing

Sentence case. Say what it is, not what it does for you. An empty state gives the next step. An error says what happened and what to try.

## States of every page

Loading keeps the final geometry with quiet rules, so nothing shifts. Empty explains and offers the next step. Error keeps everything that
did load. Partial says which part of the period is still running. No permission looks the same as not found.
