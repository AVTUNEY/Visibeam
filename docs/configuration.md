# Configuration

Every setting of both hosts. In an environment variable, `:` becomes two underscores: `Collection__Secret`. Items of a list are numbered:
`Collection__BlockedNetworks__0`. A command-line argument is written `--Collection:Secret=...`. Both hosts read their settings once, at the start.
`ConfigurationTests` compares this page with the code, so a setting without a row here fails the build.

## Both hosts

`Branding` must be the same for both, because the dashboard shows the tracking code that the collector serves.

| Setting | Default | What it does |
|---|---|---|
| `Branding:ProductName` | `Visibeam` | Name shown in the dashboard and in mail |
| `Branding:LogoPath` | `/brand/mark.svg` | Address of the logo and tab icon, inside the dashboard |
| `Branding:TrackerFile` | `beam.js` | File name of the tracker. Its parts follow it: `beam.vitals.js`, `beam.errors.js` |
| `Branding:TrackerGlobal` | `visibeam` | Name of the tracker's object on a page, and the start of its stored names |
| `Database:OwnerConnection` | none | Connection of the role that owns the tables. Web only; it migrates and creates the two other roles |
| `Database:WebConnection` | none | Connection of the web host, bound by row-level security |
| `Database:CollectorConnection` | none | Connection of the collector, which may only write events. The web host reads its user and password when it creates the role |
| `Database:MigrateOnStart` | `true` | The web host brings the database up to date when it starts. With `false` somebody else has to |

## Collector

| Setting | Default | What it does |
|---|---|---|
| `Collection:Secret` | none | Required, at least 32 characters. Turns an address and a browser into a pseudonym. After a change every visitor is new |
| `Collection:Path` | `/api/collect` | Address that receives events. The tracker is served with it |
| `Collection:PreflightMaxAge` | `86400` | Seconds for which a browser may remember that it is allowed to send. Browsers have their own upper limit, mostly two hours |
| `Collection:SaltRotation` | `Monthly` | How long a visitor keeps the same pseudonym: `Monthly`, `Weekly`, `Daily` or `Never` |
| `Collection:AllowClientSalt` | `false` | Lets the tracking code choose its own salt |
| `Collection:AcceptServerSideFields` | `false` | Accepts the time, address and browser of a visitor in the event itself, for imports and servers |
| `Collection:FilterBots` | `true` | Leaves out known bots |
| `Collection:RemoveTrailingSlash` | `false` | Counts `/about/` as `/about` |
| `Collection:GeoDatabasePath` | none | File in the MaxMind format for country, region and city. Without it these stay empty |
| `Collection:BlockedNetworks` | none | List of networks whose events are left out, such as `203.0.113.0/24` |
| `Collection:TrustedProxies` | none | Networks whose forwarded client address is believed. None means the private networks: `127.0.0.0/8`, `::1/128`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fc00::/7`. Entries replace them |
| `Collection:ClientAddressHeader` | none | Header with the client address, read from trusted proxies only. Without it `X-Forwarded-For` is read |
| `Collection:AcceptPlaceHeaders` | `false` | Believes the country, region and city that Cloudflare, Vercel or CloudFront send, from trusted proxies only |
| `Collection:ErrorsPerMinute` | `120` | Errors accepted per site and minute in each collector |
| `Collection:QueueCapacity` | `20000` | Events that may wait in memory. Above that the collector answers 503 and the tracker tries again |
| `Collection:MaxBatchSize` | `1000` | Events written to the database at once |
| `Collection:Writers` | `2` | Connections that write at the same time |
| `Collection:SpoolDirectory` | `spool` | Folder for events while the database is away. It must survive a restart |
| `Collection:MaxSpoolBytes` | `2147483648` | Largest size of that folder |
| `Recording:LargestChunkBytes` | 1048576 | Largest piece of a recording as it is sent, compressed |
| `Recording:LargestChunkBytesUnpacked` | 12582912 | Largest piece of a recording after unpacking. Protects against archives that swell |
| `Recording:LargestRecordingBytes` | 26214400 | Compressed size at which a recording ends |
| `Recording:MostChunks` | 2000 | Pieces after which a recording ends |
| `Recording:SiteBytesPerDay` | 1073741824 | Compressed recordings a site may send in a day; later ones are refused |

## Web

| Setting | Default | What it does |
|---|---|---|
| `Collector:PublicUrl` | none | Address of the collector as browsers see it. It starts the tracking code and, without the next two, links and pixels |
| `Collector:LinksUrl` | none | Another address that leads to the collector, for tracked links |
| `Collector:PixelsUrl` | none | The same for tracking pixels |
| `Proxy:Trusted` | none | Networks whose `X-Forwarded-For` and `X-Forwarded-Proto` are believed. None means the private networks: `127.0.0.0/8`, `::1/128`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fc00::/7`. Entries replace them |
| `Api:RequestsPerMinute` | `300` | Requests to the API and the tools that one key may send per minute, on each web host |
| `Api:RequestsAtOnce` | `8` | Requests of one key that are answered at the same time; four times as many wait |
| `Icons:Enabled` | `true` | Asks each site for its icon. With `false` a globe is shown |
| `Mail:Folder` | none | Folder into which letters are written as `.eml` files. Without it no mail is sent |
| `Mail:From` | `reports@localhost` | Sender of every letter |
| `Mail:PublicUrl` | none | Address of the dashboard, which starts every link in a letter |
| `Plans:Standard` | `unlimited` | Plan of a workspace that has not chosen one. It must be among those offered |
| `Plans:Offered` | none | Plans by their code, each with limits, names and price (ADR-0017). Without any there is one plan without limits. The same on every web host |
| `Billing:Provider` | none | `local` lets owners choose a plan on a practice page that moves no money. Without it administrators assign plans |
| `Signals:Enabled` | `true` | Checks alerts and sends email reports in the background |
| `Signals:IntervalSeconds` | `30` | Pause between two checks |
| `Protection:Secret` | none | At least 32 characters. Encrypts the key ring in the database (ADR-0016). Production sets it, the same on every host. After a change second factors must be reset |
| `SingleSignOn:Issuer` | none | Address of the OpenID Connect provider. Without it there is no single sign-on |
| `SingleSignOn:ClientId` | none | Name of this installation at the provider |
| `SingleSignOn:ClientSecret` | none | Secret of this installation at the provider |
| `SingleSignOn:Name` | none | Name on the button. Without it the host name of the provider |
| `SingleSignOn:Domains` | none | List of email domains that may sign in this way. At least one is needed |
| `SingleSignOn:CreatesPeople` | `false` | Creates an account for somebody who has none |
| `SingleSignOn:Role` | `Standard` | Role of accounts created this way: `ViewOnly` or `Standard` |

## Settings of .NET

| Setting | What it does |
|---|---|
| `ASPNETCORE_HTTP_PORTS`, `ASPNETCORE_URLS` | Ports and addresses to listen on |
| `ASPNETCORE_ENVIRONMENT` | `Production` unless set. `Development` adds `/design` and `/dev/console` and shows errors in full. Only outside of it the web host sends the transport security header, and only over HTTPS |
| `AllowedHosts` | Host names that are answered, `*` for all. A custom domain of a workspace must be among them |
| `Logging:LogLevel:Default` | Detail of the log, such as `Information` or `Debug`. `Logging:LogLevel:<category>` sets it for one part |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Sends metrics and traces there. Without it nothing leaves the installation |

The time zone of the server never matters. Invitations, the sign-in form and who may create workspaces are set on the page Administration,
because they change while the product runs.
