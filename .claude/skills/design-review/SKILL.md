---
name: design-review
description: Review a Visibeam page or component against the design quality bar with real screenshots. Use before calling any interface work done.
---

1. Run the app with demo data (`scripts/dev.sh`) and open the page in a real browser.
2. Run `npm run shots -- <path>` in `tests/browser`: 390, 1440 and 2560 px, light and dark. Look at every image.
3. Judge against `docs/design/README.md`. Ask: could this belong to any SaaS template? Is the beam doing work? What is the first
   thing the eye lands on, and is it the most important thing? Is anything decorative?
4. Check loading, empty, error, partial and no-permission states, long names, Georgian text, zero and very large numbers.
5. Use it with the keyboard only. Check focus order, visible focus and Escape. Run the axe check. Check reduced motion.
6. The console and network panel must be clean.
7. List the problems, most visible first; fix them; take the screenshots again.
