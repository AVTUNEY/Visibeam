---
name: add-ui-component
description: Add or change a component in the Visibeam design system. Use before writing any new visual element or CSS.
---

1. Look in `src/Visibeam.Components` and the `/design` gallery first. Extend an existing component if the purpose is the same.
2. Read `docs/design/README.md`. Use tokens only: no literal colour, spacing, radius, duration or font size in component CSS.
3. Create `Vb<Name>.razor` and `Vb<Name>.razor.css` in the matching group. Parameters are typed; no data access; no hardcoded text.
4. Cover every state: default, hover, focus-visible, active, disabled, loading, empty, error, long text, Georgian text.
5. Keyboard and screen reader behaviour follows the ARIA authoring practices for that pattern. Colour is never the only signal.
6. Add it to the gallery with each state, and a bUnit test for markup and keyboard behaviour.
7. Run `design-review` on it.
