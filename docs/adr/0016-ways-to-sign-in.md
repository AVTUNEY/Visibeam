# ADR-0016: Second factor, API keys and single sign-on

Status: proposed (M6).

## A sign-in has steps

A right password, or a provider's word, opens a session only if nothing more is asked. Otherwise it creates a row in `sign_in_challenges` and a
cookie `sign-in` that is sent to `/sign-in` only. Nothing but `SecondStepService` reads that table, so no page has to check whether a sign-in is
complete: without the last step there is no session. A challenge lasts ten minutes, works once, and ends when the password changes, the account is
disabled or its second factor is reset.

- Wrong passwords get the same answer after the same work, with or without an account or a second factor. Who sees the second step knew the password.
- A second factor is asked for after single sign-on too. The provider replaces the password, not the second factor.
- Who must have one: everybody, the members of a workspace, or one person. The rule is applied at the next sign-in; open sessions and keys stay.

## Codes

- RFC 6238 with HMAC-SHA-1, 6 digits and 30 seconds, because every authenticator app knows this. One step before and after is accepted.
- The last accepted time step is stored, and only later ones count. The code that confirmed the set-up cannot sign in either.
- Every attempt takes a row lock. Five wrong codes lock the account for 15 minutes, for codes and backup codes alike. After that each further wrong
  code locks it again, until one is right. The count is in the database, so it holds for all hosts and after a restart.
- Ten backup codes of 80 random bits, stored as SHA-256. A slow hash would add nothing to a secret that cannot be guessed.
- Turning it on ends the other sessions. Turning it off needs password and code, and where it is required it ends every session, so the next step is
  a new set-up. An administrator can reset somebody else's, never their own.
- The QR code is drawn by `QrCode` in `Visibeam.Components`, so the key reaches no other service.

## Encryption at rest

The key of an app is encrypted with ASP.NET Core data protection, with the person in the purpose, so a copied value is useless for another account.
The key ring is in the table `protection_keys`. All hosts share the database already, so several hosts and restarts need nothing else, and no
volume can be forgotten. `Protection:Secret` (32 characters or more) encrypts the ring itself with AES-GCM. Without it a copy of the database
contains the ring too, and the host warns in its log. **Production sets it.** It must be the same on every host and must not change: after a change the
keys of second factors cannot be read, codes are refused, and second factors must be reset. The ring protects anti-forgery tokens as well.

## API keys

`key_` and 256 random bits, shown once, stored as a hash. Rights are read only, or read and change; workspaces are named one by one.

1. `find_api_key(hash, moment)` is the only way from a key to a person. It returns ids and the role each workspace gives at that moment: the lower one
   of the person's role and the key's. A key never holds more than *member*, so it cannot manage people, settings of a workspace or its log.
2. The web role cannot list keys without naming the person in `app.person_id`.
3. `WorkspaceAccess` made from it is checked again by `open_workspace` (ADR-0012). `IsThroughKey` marks it; leaving a workspace refuses it.
4. The scheme `ApiKey` is not the default. It runs only for endpoints mapped through `MapKeyApi()`, under `/api`, and for `/mcp` (ADR-0018). Its principal holds the id of the key and
   no person, so anything that asks for a person finds none. Everywhere else the header is ignored.
5. The API reads no cookie, therefore it needs no anti-forgery token, and it sends no CORS headers.

Keys end with their day, when revoked, or with the account. A change of the password does not end them; the same page lists them.

## Single sign-on

OpenID Connect with the code flow, PKCE, state and nonce, set up by the operator in `SingleSignOn`: `Issuer`, `ClientId`, `ClientSecret`, `Name`,
`Domains`, `CreatesPeople` (off) and `Role` (view only or standard, never administrator). An unsafe configuration stops the start. The redirect address
to register is `/sign-in/answer`.

- Only an address that the provider calls verified, and whose domain is listed, counts. Both statements must come from the same answer. Unsigned
  tokens are refused, although the standard allows them here.
- A person is recognised by issuer and subject, not by address. An address given to somebody else does not open the account of its former owner.
- An existing account with a password is connected only in a browser where its owner is signed in: the first attempt leads to the sign-in page,
  and after the password the provider is asked again. An account that never had a password, and no connection yet, is connected at once.
- Signing out ends our session. The session at the provider is not ours to end.

## Rejected

- A flag "second factor missing" on the session: every page and endpoint would have to look at it.
- Keys in a folder for the key ring: several hosts would need a shared volume.
- The session at the provider as proof of a second factor: providers report it in different ways, and some not at all.
