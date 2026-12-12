# Visibeam.Web

**Purpose.** The dashboard host. Runs the migrations, first-run set-up, sign-in and every page.

**Depends on.** `Visibeam.Domain`, `Visibeam.Storage`, `Visibeam.Analytics`, `Visibeam.Components`.

| Folder | Holds |
|---|---|
| `Hosting` | Start-up, security headers, rate limits, languages, health |
| `Accounts` | Session cookie, authentication, `CurrentWorkspace`, small form actions |
| `Features/<Area>` | Pages. `Shell` has the frame, menus and command palette |
| `Resources` | `Text.resx` and one file per language; `names.<language>.json` with country and language names from CLDR |

**Invariants.** A page gets its `WorkspaceAccess` from `CurrentWorkspace`, never from the address alone. What a view shows is in its address
(`OverviewAddress`); the page listens for address changes, because the router does not rerun a page when only the query changes. A part that
fails to load is shown as failed, and the rest stays. Every form action takes a form value, because only then is the anti-forgery token checked.

**Adding a language.** Copy `Text.resx` to `Text.<code>.resx`, add `names.<code>.json` and the code to `Languages`. `TextTests` checks the rest.

**Log events.** 3001 to 3099 pages.
