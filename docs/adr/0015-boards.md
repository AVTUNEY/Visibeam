# ADR-0015: Boards and personal dashboards

Status: proposed (M4).

## One table, one layout

A board is a row in `boards` with its name, description and layout. The layout is JSON: an ordered list of parts, each with a kind, a site, a width, a
height and the few choices of its kind. Kinds, fields and sizes are stored by name, so that a new value in the middle of an enum changes no board.
A board is always read and written whole, so a table of parts would give nothing but joins.

The personal dashboard is a board with a person. There is one per person and workspace. Its policy compares the person with `app.viewer_id`, which every
session of a person sets next to the workspace. `app.person_id` is not used for this, because it opens the list of a person's other workspaces.

## Order instead of coordinates

Parts flow into rows of twelve columns in their order. Width is a third, a half, two thirds or full, height is low, medium or tall. The order is the one
truth: it is the reading order for screen readers, the order on phones, and what keys and dragging change. Free positions would need rules for
holes and overlaps, and a second layout for phones.

## Sites in a layout

A layout is data that names sites, so it is never trusted. `BoardService` refuses a new part whose site, goal or funnel is not in the workspace. The page
opens every site through the workspace of the viewer again, so an id written into the table by hand shows "no longer exists", like a deleted site.
Parts of a deleted site stay until somebody removes them: a hole nobody explains is worse, and the rest of the board can still be saved.

## Saving

A save names the version it is based on and is refused when the board has changed since.

## Consequences

- A board shows as many queries as it has parts, four parts at a time. There is no cache yet.
- A site that moves to another workspace disappears from the boards of the old one.
