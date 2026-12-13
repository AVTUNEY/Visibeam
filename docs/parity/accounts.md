# Accounts and administration

Who can do what.

| # | Capability | Reference | Milestone | Status |
|---|---|---|---|---|
| U1 | Sign in and sign out; changing a password ends other sessions | `api/auth/login`, `api/auth/logout`, `lib/auth.ts` | M1 | done |
| U2 | First owner. The reference ships a default admin password; ours creates the owner on first run | `hasDefaultPassword` | M1 | done |
| U3 | Global roles: administrator, user, view only | `lib/constants.ts` (`ROLES`) | M6 | done |
| U4 | Teams: create, rename, delete | `api/teams` | M6 | done |
| U5 | Team roles: owner, manager, member, view only, and what each may do | `ROLE_PERMISSIONS`, `permissions/*` | M6 | done |
| U6 | Join a team by code; add, change and remove members; leave | `api/teams/join`, `api/teams/[teamId]/users` | M6 | done |
| U7 | A view-only person stays view only inside every team | `permissions/website.ts` | M6 | done |
| U8 | API keys: create, show once, list, revoke, last used; stored as a hash. A key can never reach password, key, two-factor, sign-in, people or administration functions | `lib/api-key.ts`, `api/me/api-keys` | M6 | done |
| U9 | Two-factor sign-in with an authenticator app | `lib/two-factor/totp.ts`, `api/2fa` | M6 | done |
| U10 | Single-use backup codes | `lib/two-factor/backup-codes.ts` | M6 | done |
| U11 | Codes cannot be reused; attempts are limited and locked out | `lib/two-factor/replay-prevention.ts`, `rate-limit.ts` | M6 | done |
| U12 | Two-factor required for everyone, a team or a person, with setup forced at sign-in; an administrator can reset a person's two-factor | `api/admin/2fa/global`, `api/admin/teams/[teamId]/2fa`, `api/admin/users/[userId]/2fa` | M6 | done |
| U13 | Single sign-on. The reference takes a finished token from another page; ours is an OpenID Connect client | `api/auth/sso`, `app/sso` | M6 | done |
| U14 | Switch the sign-in form off | `DISABLE_LOGIN` | M6 | done |
| U15 | Profile: name, role, picture. No picture yet | `(main)/settings/profile` | M6 | partial |
| U16 | Change password | `api/me/password` | M6 | done |
| U17 | Preferences: theme, language, time zone, first day of the week, default range. Time format follows the language; no currency yet | `(main)/settings/preferences` | M1 (theme), M6 (all) | partial |
| U18 | Admin: people, with create, role, disable, delete. Not yet: their sites and teams, a new email address | `(main)/admin/users`, `api/users` | M6 | partial |
| U19 | Admin: teams | `(main)/admin/teams` | M6 | done |
| U20 | Admin: sites. A list; changing them needs a membership | `(main)/admin/websites` | M6 | partial |
| U21 | Admin: security settings | `(main)/admin/security` | M6 | done |
| U22 | Lists of my sites and my teams | `api/me` | M6 | done |
| U23 | Subscription state blocks access when past due; closed cloud code in the reference, ours is plans and metering, with a stand-in for the payment provider | `lib/subscription.ts`, `api/auth/subscription` | M6 | done |
| U24 | Forgotten-password recovery. Our addition; the reference has none, an administrator sets a new password | none | M6 | done |
