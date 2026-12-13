# Settings of the reference

Environment variables of the reference that a customer can set, and what becomes of each. Our settings are documented in
[docs/configuration.md](../configuration.md), which a test compares with the code. Variables of the vendor's cloud, build tools and tests are left out.

| Reference | Meaning | Ours | Milestone |
|---|---|---|---|
| `DATABASE_URL`, `DIRECT_DATABASE_URL` | Database | replace: `Database:OwnerConnection`, `Database:WebConnection`, `Database:CollectorConnection`, one per role | M1 |
| `APP_SECRET` | Signing and session hashing | replace: `Collection:Secret`; no fallback, at least 32 characters | M1 |
| `SALT_ROTATION`, `ENABLE_CLIENT_SALT` | Visitor salt | keep: `Collection:SaltRotation`, `Collection:AllowClientSalt` | M1 |
| `CLIENT_IP_HEADER`, `TRUSTED_PROXIES` | Client address | keep: `Collection:ClientAddressHeader`, `Collection:TrustedProxies`, `Proxy:Trusted`, safe by default (D10) | M1 |
| `SKIP_LOCATION_HEADERS` | Ignore place headers from a CDN | replace: `Collection:AcceptPlaceHeaders`, only from a trusted proxy, off by default | M1 |
| `GEOLITE_DB_PATH`, `GEO_DATABASE_URL`, `MAXMIND_LICENSE_KEY`, `SKIP_BUILD_GEO` | Geolocation database | keep the path: `Collection:GeoDatabasePath`; download in M8 | M1, M8 |
| `IGNORE_IP` | Blocked addresses | keep: `Collection:BlockedNetworks` | M1 |
| `IGNORE_ASN`, `GEOLITE_ASN_DB_PATH` | Blocked network operators | keep | M6 |
| `DISABLE_BOT_CHECK` | Count bots | keep: `Collection:FilterBots` | M1 |
| `REMOVE_TRAILING_SLASH` | Path clean-up | keep: `Collection:RemoveTrailingSlash` | M1 |
| `TRACKER_SCRIPT_NAME`, `COLLECT_API_ENDPOINT` | Renamed script and path | keep: `Branding:TrackerFile`, one name; `Collection:Path` | M1 |
| `TRACKER_SCRIPT_URL` | Proxy the script from elsewhere | drop: the collector serves it, and it can be self-hosted as a file | none |
| `CORS_MAX_AGE` | Preflight cache | keep: `Collection:PreflightMaxAge` | M1 |
| `ERRORS_PER_MINUTE` | Error quota per site | keep: `Collection:ErrorsPerMinute`; per plan later | M5 |
| `BASE_PATH` | Sub-path | keep | M8 |
| `FORCE_SSL` | Transport security header | keep: always on in the dashboard outside `Development`, when served over HTTPS; nothing to set | M1 |
| `ALLOWED_FRAME_URLS` | Who may embed shares | each share has its own list (ADR-0013) | M4 |
| `LINKS_URL`, `PIXELS_URL` | Separate domain for links and pixels | keep: `Collector:LinksUrl`, `Collector:PixelsUrl` | M3 |
| `DEFAULT_LOCALE`, `DEFAULT_CURRENCY` | Defaults for new people | keep, per workspace | M6 |
| `DISABLE_LOGIN` | Hide the sign-in form | keep | M6 |
| `TWO_FACTOR_ENCRYPTION_KEY` | Encrypts authenticator secrets | replace: the data-protection key ring, `Protection:Secret` | M6 |
| `DISABLE_UI` | API only | keep | M7 |
| `MCP_ENABLED` | MCP endpoint | keep | M7 |
| `FAVICON_URL` | Third-party site icons | replace: icons are fetched by the server and cached, so a vendor does not learn which sites are watched | M2 |
| `SKIP_DB_CHECK`, `SKIP_DB_MIGRATION` | Start without migrating | keep: `Database:MigrateOnStart` | M1 |
| `LOG_QUERY` | Log SQL | replace: `Logging:LogLevel` | M1 |
| `PRIVATE_MODE`, `DISABLE_TELEMETRY`, `DISABLE_UPDATES` | No calls to the vendor | drop: there are none | none |
| `USE_UUIDV7` | Time-ordered ids | drop: always on | none |
| `CLICKHOUSE_URL`, `KAFKA_*`, `REDIS_URL`, `DATABASE_REPLICA_URL` | Other stores | deferred (P15 to P17) | after v1 |
| `HOSTNAME`, `PORT`, `TZ` | Process settings | keep: `ASPNETCORE_URLS`, `ASPNETCORE_HTTP_PORTS`; the server's time zone never matters | M1 |
