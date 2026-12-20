# Public website (CarWash.Hub.Site) and its CMS

The Cloud Route Tech website is a separate ASP.NET Core host, `src/CarWash.Hub.Site`. It renders the
design template (*Cloud Route Tech Website — Home (AR / EN)*) as server-side Razor Pages, in Arabic
at `/` and English at `/en`. Everything on the page is edited by Super Admins in the dashboard under
**Public site**, saved as a draft, previewed, and published.

No credentials belong on this page.

## How it fits together

```
carwash.cloudroute-jo.com   (CarWash.Hub.Api + the dashboard)      cloudroute-jo.com / www   (CarWash.Hub.Site)
  Public site pages (Super Admin)                                    Razor Pages + /js/site.js, no sign-in
    edit the draft  ── site.* tables                                 reads the newest publication (cached, rechecked every 30 s)
    Publish/Restore ── site.publications (JSON snapshot) ─────────►  /  and  /en
    Preview         ── site.preview_tokens (30 min) ──────────────►  /preview/{token}  and  /en/preview/{token}
    ContactRequestWorker (every 20 s) ◄── site.contact_requests ◄──  POST /contact  and  /en/contact
      → live badge in the dashboard, e-mail over SMTP
```

- **One database.** All site tables live in the SQL schema `site` (`site.texts`, `site.list_items`,
  `site.locations`, `site.governorates`, `site.settings`, `site.sections`, `site.images`,
  `site.media`, `site.publications`, `site.preview_tokens`, `site.contact_requests`). The site's
  locations are their own table, unrelated to `dbo.gas_stations`.
- **The dashboard host owns the database.** It applies migrations (`Seed:ApplyMigrations`) and
  seeds the template's content on start, publishing it as version 1 when nothing is published
  yet. The site never migrates or seeds.
- **E-mail is sent by the dashboard host**, not the site: the site only stores the request. The
  SMTP password therefore never sits on the public site, and a recycle cannot lose a notification.

## Editing and publishing (for the owner)

| Page | What it does |
|---|---|
| Public site › Overview and publishing (`/admin/site`) | What is live and when it was published; whether the draft differs; values that still look like template placeholders (`[...]`, `example.com`); **Preview the draft** (a link valid for 30 minutes); **Publish**; the history with **Restore**. |
| Content (`/admin/site/content`) | Every text, section by section, Arabic and English side by side; each section's lists (add, edit, reorder, hide, delete); hide or show a section. Includes **Frequently asked questions** (question and answer in both languages). |
| Locations (`/admin/site/locations`) | The public list and map: name, area, governorate, status (open / new / coming soon), position on the illustrative map (click to place), optional coordinates or a directions link; archive and restore; governorates. |
| Images (`/admin/site/images`) | The seven pictures, including the **sharing picture** link previews show (1200 × 630, JPEG or PNG). PNG, JPEG or WebP up to 3 MB; the type is checked from the file's bytes, photo metadata (EXIF/GPS) is removed. |
| Contact and search (`/admin/site/settings`) | Phone, e-mail, Facebook link; the page title and description used by search engines and link previews. |
| Contact requests (`/admin/contact-requests`) | Every message from the form: status tabs, search, call or WhatsApp, a note, delete for good. New ones show as a badge in the menu within about 20 seconds. |

- Changes go to the **draft**. The public site changes only when someone presses **Publish**; it
  shows the new version within about 30 seconds.
- **Restore** puts an earlier version back into the draft *and* publishes it as a new version, so
  the next Publish does not bring the newer edits back.
- `{stations}` and `{governorates}` in texts and hero figures are replaced by the number of open
  locations and of governorates that have one.
- Before go-live, replace the template's placeholders - the overview lists them: the e-mail address
  (`info@example.com`, `[البريد الإلكتروني]`), the future solutions (`[الحل القادم]`, `[حل مستقبلي]`),
  the upcoming station, its opening date, and YallaCharge's location.

## Search engines and AI assistants

What the site gives Google, Bing and AI assistants (ChatGPT, Claude, Gemini, Perplexity, Copilot),
all built from the **live** version, so it never says more than the page:

| What | Where |
|---|---|
| Title, description, canonical link, language alternates (`hreflang`), link-preview tags with the picture's size and description, `robots` with large image previews | `<head>` of `/` and `/en` (`Pages/Shared/_Layout.cshtml`) |
| **Structured data** (JSON-LD, schema.org): the company with its Arabic name, logo, phone and Facebook; the site; the page; the WASH ME service with its prices in JOD; every open station as a car wash (`AutoWash`) with its area, governorate, directions and - once entered - its coordinates; the questions and answers (`FAQPage`) | A `<script type="application/ld+json">` in the head (`SiteStructuredData`). Data, never run by browsers, so the CSP is unaffected. |
| **robots.txt**: everything allowed except previews and health; the AI crawlers (GPTBot, OAI-SearchBot, ChatGPT-User, ClaudeBot, Claude-SearchBot, PerplexityBot, Google-Extended, Applebot-Extended, Bingbot, CCBot and others) named in their own group and welcome - the owner's choice (2026-12-20) | `/robots.txt` (`SiteEndpoints.AiCrawlers`) |
| **sitemap.xml** with both languages | `/sitemap.xml` |
| **llms.txt**: the page as one markdown document, English then Arabic (company, machine, prices, every station with directions, partnership, questions, contact). No major engine officially promises to read it yet; it costs nothing. | `/llms.txt` (`SiteLlmsText`) |
| **IndexNow**: each new published version is announced to Bing (which feeds ChatGPT search and Copilot) and the other IndexNow engines within seconds | `IndexNowNotifier`; off until `SiteHost:IndexNowKey` is set. The log says "IndexNow accepted version N". |
| One address per page: `http://` and `www` move permanently to `https://cloudroute-jo.com`; `/Index`, `/en/`, `/EN` move to `/` or `/en` (301); `/error` alone is a 404 | `Program.cs`, `SiteCanonicalPathRule` |
| Compressed pages (Brotli or gzip) | `Program.cs` - see [Security](#security) |
| **Crawler visits in the log**: one line per request from Bing, Google, OpenAI (OAI-SearchBot, ChatGPT-User, GPTBot), Anthropic, Perplexity, Apple, DuckDuckGo, Meta, Common Crawl and the link-preview fetchers (Facebook/WhatsApp, X, LinkedIn), with the path, status and time | `CrawlerVisits`, first in the pipeline. In the site's `logs/site-*.log`, lines start with `Crawler`, e.g. `Crawler Bingbot (Bing, Copilot, ChatGPT search): GET /en answered 200 in 41 ms from 40.77.167.1`. The name comes from the User-Agent, which can be faked; Bing's and Google's addresses can be confirmed by reverse DNS. Preview tokens are never written. |

**What the owner keeps up to date** (dashboard, then Publish):

- **Page title and description** per language (Contact and search). About 60 characters for the
  title and 155 for the description show in results: say what and where first, the brand last.
- **Frequently asked questions** (Content › Frequently asked questions). Start each answer with the
  answer itself; assistants quote these word for word. **Prices are written into one answer** -
  change it when the price list changes. `{stations}` and `{governorates}` fill in the counts. The
  section hides itself while it has no question.
- **The sharing picture** (Images) - what WhatsApp, Facebook, LinkedIn and X show. JPEG or PNG at
  1200 × 630; WebP is not shown everywhere. Empty: the banner stands in.
- **Coordinates of every station** (Locations). They go into the structured data and give exact
  directions links instead of a search by name.
- The real e-mail address. The template's `info@example.com` is never put into the structured data
  or llms.txt, but it still shows on the page until it is replaced.

**Once, outside the site:** verify the domain in Google Search Console (a DNS `TXT` record at
Hostinger), submit `https://cloudroute-jo.com/sitemap.xml`, and request indexing of `/` and `/en`;
in Bing Webmaster Tools import the property from Search Console and submit the sitemap. A Google
Business Profile for the company does more for local and Maps answers than anything on the page.

## Security

- **No sign-in on the site at all.** Editing happens only in the dashboard, Super Admins only; every
  CMS service checks the role again.
- **Headers on every response:** a content security policy that allows scripts only from
  `/js/site.js` (no inline executable script or handler anywhere; the JSON-LD block is data that
  browsers never run), styles from the page (the design is built on
  style attributes), and nothing from any other origin - fonts and pictures are served by the site
  itself. Also `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, a referrer policy, a
  permissions policy, `Cross-Origin-Opener-Policy`, and HSTS for one year **without**
  `includeSubDomains`, so the apex never forces HTTPS on other subdomains. Preview pages also send
  `no-store`, `noindex` and no Referer.
- **Contact form, outermost first:** a rate limit per address (5 per 15 minutes; an IPv6 address
  counts as its /64), a global per-address limit on pages, the antiforgery token (a `__Host-`
  cookie, Secure, HttpOnly, SameSite=Strict), a 16 KB body limit, a hidden honeypot field, a signed
  timing token (anything sent within 3 seconds of the page is a script; tokens expire after 6 hours),
  validation, and daily caps in the database (3 per phone number, 20 per address) that survive IIS
  recycles. Messages with more than two links are stored as spam and never e-mailed. Names and
  messages are stored as plain text with control and bidi-override characters removed, shown
  encoded, and e-mailed as plain text.
- **Content is plain text.** The CMS never stores HTML and the site never renders any.
- **Pictures:** only those the live version shows are served at `/media/{id}`; unpublished uploads
  are visible only in the dashboard (`/admin/site/media/{id}`, Super Admins).
- **Compression:** the application compresses pages, robots, the sitemap and llms.txt (Brotli or
  gzip; the Arabic page's 130 KB of HTML goes out as about 19 KB); CSS, JavaScript and fonts are served pre-compressed;
  IIS's own compression stays off in `web.config`. This is safe from BREACH because the attack needs
  a secret that repeats in every response next to input the attacker controls, and neither holds:
  the antiforgery and timing tokens are encrypted afresh for every response, and no page echoes
  anything from the request. A site test sends a marker in queries and paths and fails if it ever
  comes back; keep it passing (until 2026-12-20 pages were sent uncompressed instead).
- **Logs:** no names, phones or messages are logged. In production `Microsoft.AspNetCore` logs at
  Warning, so preview URLs (which hold the token) do not reach the application log; IIS's own logs
  may still record them, and the token expires after 30 minutes.

## Configuration

**Site (`src/CarWash.Hub.Site`)** - in the server's `appsettings.Production.json`, never in the repository:

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | The same database as the dashboard. |
| `SiteHost:CanonicalOrigin` | `https://cloudroute-jo.com` - canonical links, language alternates, sitemap, social previews, structured data, llms.txt. |
| `SiteHost:IndexNowKey` | 8 to 128 letters, digits or dashes (use 32 hex characters, e.g. a GUID without dashes). Served at `/{key}.txt`; each new published version is then announced to IndexNow. Empty: off. |
| `AllowedHosts` | Defaults to `cloudroute-jo.com;www.cloudroute-jo.com;localhost`. Add the host's temporary address while testing on it. |
| `SiteRateLimiting:*` | `Enabled`, `ContactPermitLimit` (5), `ContactWindowMinutes` (15), `PagePermitLimit` (240), `PageWindowSeconds` (60). |
| `SiteContact:*` | `LimitsEnabled`, `PerPhonePerDay` (3), `PerIpPerDay` (20), `MaxLinks` (2). |

`www.cloudroute-jo.com` is redirected permanently to `cloudroute-jo.com`.

**Dashboard host (`src/CarWash.Hub.Api`)** - additions:

| Key | Purpose |
|---|---|
| `Site:PublicBaseUrl` | `https://cloudroute-jo.com` - for the CMS's preview links and "open the live site". |
| `Email:Enabled`, `Email:Host`, `Email:Port` (587), `Email:Security` (`StartTls` or `SslOnConnect`), `Email:UserName`, `Email:Password`, `Email:FromAddress`, `Email:FromName` | The SMTP account notifications are sent through. Off until `Enabled` is true. |
| `ContactNotifications:Recipients` | The addresses that get an e-mail per request. Empty: no e-mail. |
| `ContactNotifications:PollSeconds` (20), `EmailWindowHours` (48) | How often new requests are looked for; how old an unsent one may be and still be e-mailed. |
| `Dashboard:PublicBaseUrl` | Already used for QR stickers; also the link in the notification e-mail. |

## Running it locally

```powershell
dotnet run --project src/CarWash.Hub.Api --launch-profile https    # https://localhost:7180 - migrates and seeds
dotnet run --project src/CarWash.Hub.Site --launch-profile https   # https://localhost:7190
```

Both read `carwash_hub_dev` from their `appsettings.Development.json`. Start the dashboard host first
on a new database: it creates the `site` tables and publishes the template.

## Tests

- `tests/CarWash.Hub.UnitTests/Site` - the catalog, the page view (mirroring, Arabic digits, the dual,
  counts, directions, invariant numbers, the questions section's visibility, the sharing picture),
  the structured data and llms.txt, the image inspector, the text rules.
- `tests/CarWash.Hub.IntegrationTests/Site` - seeding, publish, restore, preview expiry, list rules,
  governorates, uploads, Super Admin only, contact requests and their caps.
- `tests/CarWash.Hub.Site.IntegrationTests` - the site itself over HTTP: both languages, headers,
  every contact-form protection, the rate limit's answer in the page's language, pictures, preview,
  robots (AI crawlers), sitemap, llms.txt, structured data, compression, the permanent redirects,
  nothing echoed back, IndexNow after a publish (against a stub - tests never call the real service)
  and the 404 page. Its own database, `carwash_hub_site_test`.

All three need `CARWASH_TEST_CONNECTION` (or Docker), like the rest of the integration tests.

## Deploying (SmarterASP.NET)

The site is its **own** SmarterASP site, separate from the dashboard's, but both share the plan's
limits:

- **One application pool (512 MB) for both sites.** A pool can hold only one in-process ASP.NET Core
  app, so both projects set `AspNetCoreHostingModel` to `OutOfProcess` (and workstation GC, to save
  memory). Never deploy one of them in-process while they share the pool: the two modes do not mix,
  and the dashboard, which the machines post to, could fail to start. With both running and almost
  idle the pool used about 375 MB (2026-12-20). A second pool is a paid extra.
- **One free certificate for our own domains**, used by `carwash.cloudroute-jo.com`. While it is
  used, *Request Free SSL* stays greyed out without saying why. The public site therefore has a
  bought one (see [Certificate](#certificate)).

1. **Create the site** in the SmarterASP panel and add the domain `cloudroute-jo.com` to it; that
   covers `www` too. Turn Web Deploy on for it (site → VSDeploy → Turn On), or uploads fail with 401.
   Note its server's IP address.
2. **DNS at Hostinger** (Domains → cloudroute-jo.com → DNS): an `A` record for `@` to that IP.
   `www` is a `CNAME` to `cloudroute-jo.com` and follows it. The `carwash` record stays as it is.
3. **Certificate:** one that covers both `cloudroute-jo.com` and `www.cloudroute-jo.com` (see
   [below](#certificate)). Until it is installed, keep an `app_offline.htm` in the site: the app
   redirects to HTTPS, and visitors would get a certificate warning.
4. **Deploy the dashboard host first.** Its startup applies the `SiteCms` migration and seeds the
   site content. Add `Site:PublicBaseUrl`, and the `Email` and `ContactNotifications` settings when
   the SMTP account is ready, to its server-only `appsettings.Production.json`.
5. **Deploy the site:** `dotnet publish src/CarWash.Hub.Site -c Release -o <dir>`, then a Web Deploy
   `contentPath` sync to the new site with `-enableRule:AppOffline -enableRule:DoNotDeleteRule`.
   Put its `appsettings.Production.json` (connection string, `SiteHost:CanonicalOrigin`) on the
   server by the same route the dashboard's uses.
6. **Check:** `https://cloudroute-jo.com/health/ready` says Healthy; `/` and `/en` render; the
   response headers carry the CSP and HSTS; a test message from the form appears in the dashboard
   within about 20 seconds (and by e-mail when configured).

**A release that adds catalog entries** (texts, lists, image slots - for example the questions and
the sharing picture of 2026-12-20): deploy the dashboard host first; its seeder adds them to the
**draft** only. The live site keeps showing the published version - a section without content stays
hidden - until the owner previews and publishes. Settings that only the site reads, such as
`SiteHost:IndexNowKey`, go into the site's server-only `appsettings.Production.json`.

### Certificate

Live since 2026-12-20 with a bought **SSL-S** certificate (one year, issued by SSL.com) for
`cloudroute-jo.com` and `www.cloudroute-jo.com`, installed on the plan's shared address.

- **The installed certificate expires 2027-07-06.** Paid certificates may last at most 200 days, so
  SmarterASP reissues it during the year and says it reinstalls it by itself. Check that it did
  before that date, with the command in [live-domain.md](live-domain.md#check-the-expiry-date-powershell)
  and `$h='cloudroute-jo.com'`. The order itself runs out in December 2027.
- **Domain approval is by DNS**, because the domain has no mailbox: a `CNAME` at Hostinger named
  `_6anlcfqvwmgd7hem0idzqeuyhai` pointing to `dcv.ssl.com`. Keep it; a reissue may need it.
- **To order again:** Add-ons → SSL → *SSL-S*, choose `cloudroute-jo.com` as the common name, submit,
  then SSL Manager → the order → *Edit Validation Method* → *DNS Validation*, and add the `CNAME` it
  shows. The first one was installed about 10 minutes after the record was added.
- The shop added a static IP to the order ("SNI is disabled"), but the certificate was installed on
  the shared address and works there. Never move `carwash.cloudroute-jo.com` to another address
  without checking the machines.

If SmarterASP ever puts a proxy in front of the site, every visitor would appear with the proxy's
address and share one rate-limit bucket; the site would then need forwarded-header handling for that
proxy's addresses.
