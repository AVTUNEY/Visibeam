# ADR-0006: Web host, rendering and sign-in

Status: accepted (M0).

1. **Rendering.** Sign-in and first-run set-up are static server-rendered pages that work without a circuit. The dashboard and shares
   (ADR-0013) are Interactive Server. The shell and the page's first data are prerendered, so the first paint already has numbers.
2. **No double loading.** Data loaded while prerendering is handed to the interactive render with `[PersistentState]`.
3. **State in the URL.** Range, filters, comparison and view are read from the query string by one type, `ReportView`, and every change
   navigates. Reconnecting, reloading, sharing a link and the back button all restore the same view.
4. **Circuits.** A dropped circuit resumes when possible; when it cannot, the page reloads itself at the same URL. A quiet bar tells
   the person, and numbers stay visible.
5. **Sign-in.** An opaque random token in a `Secure`, `HttpOnly`, `SameSite=Lax` cookie; the database stores its hash. Sessions can be
   listed and ended, and a password change ends the others. Open pages check every 15 seconds that their session still exists, and every
   30 seconds that the person may still see the site. The cookie is `Secure` when the request was HTTPS, also behind a trusted proxy
   (`Proxy:Trusted`). This cookie is for people who use the dashboard, never for visitors.
6. **Passwords** are hashed with PBKDF2 from `Microsoft.Extensions.Identity.Core` at its current strength, with rehash on sign-in.
   Sign-in is limited to 10 attempts in 5 minutes per network (one IPv4 address or an IPv6 /64) and 30 in 15 minutes per account, and takes
   equally long for unknown accounts. A browser in which the right password was given before has its own count (`KnownBrowser`), so strangers who guess
   cannot lock the owner out of it. Recovery and changes by a signed-in person are counted apart.
7. **First run.** There is no default account. While no person exists, the set-up page creates the owner and workspace. It needs a
   one-time code that is written to the server log, so a stranger who finds a new installation first cannot claim it.
