# Plan – TSK 2027 site

## 1. Goals

"TSK 2027" = **Tasta Skolekorps 2027** – the band's general website (this generation of it). One website for Tasta Skolekorps that:

1. Presents the band publicly – info pages, history, news, social media and a media library.
2. Gives members (families/musicians) a shared login for member-only content and tools.
3. Gives the board/committees an admin area to edit content and run the band's operational tools.
4. **Absorbs the two existing tools** – [Tilsynsvakt](https://github.com/tasta-skolekorps/tilsynsvakt) (gym-hall guard roster) and [Flaskeinnsamling](https://github.com/tasta-skolekorps/flaskeinnsamling) (bottle collection fundraiser) – so there is one codebase, one login and one deployment.
5. Integrates with **Spond** (the band's member app): read and index events, and create/update Tilsynsvakt duty events.
6. Costs as little as possible – close to **0 NOK/month** except an always-on API replica from go-live (≈ USD 4–6/month, § 5) – and is maintainable by volunteers.

### Non-goals (for now)

- Per-person user accounts, self-service registration or payments.
- Multiple environments (no staging): **production only**, deploy on merge to `main`.
- Replacing Spond as the member register or communication channel.

## 2. Roles

| Role | Authentication | Can do |
|------|---------------|--------|
| **Public** | None | Read public pages, **externally hosted video only** (YouTube and similar embeds – no stored photos/files), social embeds (click-to-load), public parts of Tilsynsvakt/Flaskeinnsamling (e.g. rode map, family info page) |
| **Member** | Cookie, issued after entering the **shared member password** | Everything Public can + member-only pages, **all stored photos/media** (except Admin-only albums), Tilsynsvakt sign-up/swap/sign-off/checklist, member event calendar (from Spond index) |
| **Admin** | Cookie, issued after entering the **separate admin password** | Everything Member can + WYSIWYG page editor, media upload/management (incl. Admin-only albums), social embed settings, Tilsynsvakt admin (guards, duties), Flaskeinnsamling admin (season, assignments, reception, PDF, import/export), Spond sync ("sync now", dry-run) |

Admin implies Member. Details in [architecture.md § Auth](architecture.md#6-authentication-and-authorization) and [ADR-0008](adr/0008-cookie-auth-shared-passwords.md).

## 3. Feature inventory

### 3.1 New site features

| Area | Feature | Role |
|------|---------|------|
| Info pages | Static/historic pages (history, about, contact, join the band, conductors, concerts archive …) rendered from stored HTML. **Historic content is imported once from [lydenavtasta.no](https://lydenavtasta.no)** (scrape/import, issue 12; details planned in that issue) | Public / Member (per page visibility flag) |
| Info pages | **WYSIWYG editor** in admin: create/edit/publish/unpublish pages, slug, title, visibility, menu order, images from media library, revision history | Admin |
| Media library | Albums, photos/files (uploaded to Blob – **Member-only or Admin-only, never public**), external video items (YouTube and similar – the only media that can be **Public**), upload, thumbnails, captions. Stored media served only via API auth check → short-lived SAS ([ADR-0005](adr/0005-file-storage-azure-blob.md)) | Member read (stored), Public read (external video only), Admin write |
| Social media | **Facebook** (Page Plugin) and **Instagram** (curated post embeds + profile link) on the front page, **TikTok maybe** (profile embed, feature-flagged); all click-to-load, no Meta/TikTok API ([ADR-0015](adr/0015-social-media-and-external-embeds.md)) | Public (settings: Admin) |
| Spond – read | Scheduled read with a **personal admin account** (can read everything); only a minimal event projection is stored as an **index**; event calendar / "what's on" lists on the site ([ADR-0010](adr/0010-spond-integration.md)) | Member (Public for events an Admin marks public) |
| Spond – write | Create/update **Tilsynsvakt duty events only** (today's one-way roster sync, T14). Other writes (e.g. Flaskeinnsamling reception) out of scope | Scheduled / Admin "sync now" |
| Cross-cutting | Login/logout for Member and Admin, Norwegian UI, mobile-first, accessibility (WCAG 2.1 AA target), privacy page | All |

### 3.2 Tilsynsvakt (from `tasta-skolekorps/tilsynsvakt`)

Handbook, roster and sign-up for *tilsynsvakter* (guards) in the Tasta skole gym hall. Today: static HTML/JS on GitHub Pages + .NET 10 minimal API on ACA + Azure Table Storage + scheduled GitHub Action that syncs to Spond.

| # | Feature | Today's role/auth | Notes |
|---|---------|-------------------|-------|
| T1 | Today's plan / usage plan of the gym hall (`data/usage-plan.json`) | Public | Static data; move to admin-editable content |
| T2 | Guard roster for a date range (open/taken shifts) | Shared password → `X-Api-Key` | Becomes **Member** |
| T3 | Sign up for a shift | Shared password | Member; guard *selects* their name (no per-user account) |
| T4 | Replace guard on a shift (optimistic concurrency, `expectedGuardId`) | Shared password | Member |
| T5 | Cancel a shift | Shared password | Member |
| T6 | Record / undo sign-off for a shift (checklist done) | Shared password | Member |
| T7 | Swap requests: create, list pending, accept, withdraw | Shared password | Member |
| T8 | Contacts list (`data/contacts.json`) | Public | Admin-editable |
| T9 | Guard checklist | Public/Member | Replaces the paper form in the binder |
| T10 | Incident report form | – | **No submission yet** – new site stores reports, visible to Admin; email later (question 11) |
| T11 | Admin: list/create/update/deactivate guards | Admin key / Basic | Becomes **Admin** cookie |
| T12 | Admin: duty list and totals, upsert duty | Admin | Admin |
| T13 | Shift calendar rules: periods (01.09–28.11, 05.01–18.06), closed ranges, Mon = board, Tue–Thu = parents, Fri none | Config | Config/admin-editable |
| T14 | One-way **Spond sync** of the roster (create/update/replace owned events, guardian invites, 48 h reminder, manual-event skip, dry-run default) every 15 min 06–23 Oslo | GitHub Action | Moves into the Spond integration module ([ADR-0010](adr/0010-spond-integration.md)) |
| T15 | Offline app shell (service worker) for use on a phone in the hallway | – | **Not ported** – Leif: offline support not needed |
| T16 | Rate limiting on login/mutations/admin, ProblemDetails with Norwegian text and stable `code` | – | Adopt as site-wide convention |
| T17 | Name normalisation script (guards named by child's last name, matched by phone) | Script | One-off; keep as admin tool only if needed |

Data: guards (name, E.164 phone, active), shifts (date, guard, sign-off), swap requests. Personal data limited to date, name and phone.

### 3.3 Flaskeinnsamling (from `tasta-skolekorps/flaskeinnsamling`)

Bottle/can collection fundraiser: musicians collect door to door in assigned *roder* (Stavanger districts) three times per season. Today: static pages on GitHub Pages + .NET 10 minimal API on ACA + Azure Table Storage (season document).

| # | Feature | Today's role/auth | Notes |
|---|---------|-------------------|-------|
| F1 | Seasons list and full season document (collections, handouts, notices, contacts, vipps, korps, assignments, reception) | Public read | Public |
| F2 | `housing` (mailbox/dwelling counts per rode) | Admin-only field | Admin |
| F3 | Import/replace whole season (JSON) + download season as JSON (backup) | Admin key | Admin |
| F4 | Edit rode assignments (rode → names) | Admin | Admin |
| F5 | Edit reception slots (date → slot → names; 6 seniors per slot, 3 slots) | Admin | Admin |
| F6 | **Rode map** (`rodekart.html`): Leaflet map, Kartverket tiles, assigned roder coloured, free roder grey/dashed, limited `shownFree` area | Public | React component; polygons from `roder.json` |
| F7 | **Rodeark PDF**: overview page + one A4 page per rode, server-drawn Kartverket maps, greyscale or `?color=true`, upcoming collection only (QuestPDF) | Admin | Server-side; tile cache + retries |
| F8 | Reception duty list (`vaktliste.html`) grouped by slot per collection date | Public | Public (names only) |
| F9 | Contact page (flaskekomité names, Vipps #, pointer to Spond for phones) | Public | Merge into site contact pages |
| F10 | Family one-pager explaining collection day (`index.html`) | Public | Becomes a WYSIWYG page |
| F11 | Printable reception check-off list ("Mottaksliste", 30 rows/A4) | Admin | Print view |
| F12 | Offline/embedded fallback snapshot of data on public pages | Public | **Not ported** – offline support not needed (Leif) |
| F13 | Calendar rules: 3 collections/season, Wednesday 17:00–20:30, handout Monday ≥ 2 weeks before, notices that week; flag non-Wednesday dates | Data/validation | Domain validation |
| F14 | (Manual, agent-assisted today) Rode assignment by vicinity/mailbox count with Geonorge geocoding; reading Spond lessons to avoid reception slot conflicts | Agent/manual | Candidate for later admin tooling via Spond index |

Privacy rules to keep: only names stored; never addresses, birth dates or parent contact info; mailbox counts admin-only.

## 4. Phased roadmap

Each phase is a GitHub milestone; each row in [workflow.md § Backlog](workflow.md#5-proposed-initial-backlog) is one issue.

| Phase | Name | Outcome | Exit criteria |
|-------|------|---------|---------------|
| 0 | **Foundations** | Repo scaffold (API, web, Aspire AppHost/ServiceDefaults, test projects), PR checks, deploy on merge, pre-launch custom domains (`ny.`/`api.`; old site keeps `www`), Member/Admin login, design shell | Empty site with login deployed to production via `main` on `ny.tastaskolekorps.no`; all PR checks green |
| 1 | **Info pages + WYSIWYG** | Public/member pages rendered from storage, admin editor, menu, historic content imported from lydenavtasta.no | Board can edit and publish pages without a developer |
| 2 | **Tilsynsvakt** | T1–T13, T16 ported (T15 offline dropped); data migration as a **separate feature** (issue 18) | Guards use the new site (old frontend shows a "moved" notice until the redirect in Phase 7) |
| 3 | **Flaskeinnsamling** | F1–F11, F13 ported (F12 offline dropped); season data migration as a **separate feature** (issue 22) | Next collection run from the new site |
| 4 | **Media library** | Albums, upload, thumbnails, Member/Admin visibility for stored media, public external video, insert into member pages | Admin can upload photos and use them in member pages; anonymous users cannot reach any stored file |
| 5 | **Spond integration** | Read + index Spond events (calendar), move Tilsynsvakt sync (T14) into site, admin "sync now"/dry-run, credential rotation runbook | Spond sync runs from this repo; old sync workflow disabled |
| 6 | **Social media** | Facebook + Instagram embeds (TikTok maybe) behind click-to-load | Front page shows the Page timeline and featured posts |
| 7 | **Decommission** | Redirect old URLs, then archive `tilsynsvakt` and `flaskeinnsamling` repos and their Azure resources (separate feature, issue 28) | Only one app in Azure |

Phases are prioritised in numeric order after Phase 0; independent work may overlap. The Tilsynsvakt/Flaskeinnsamling ports (2–3) are mostly "re-platforming" of working, tested code and should be cheap.

**Planning principle:** each feature is planned in detail when implementation starts (in its issue). This plan fixes only what blocks starting work; detail-level questions are deferred to the feature's issue, with the defaults below as the starting point.

## 5. Cost target

| Resource | Expected cost | Basis |
|----------|---------------|-------|
| Azure Container Apps (Consumption, **`minReplicas = 0` during development, 1 from go-live**, 0.25 vCPU / 0.5 GiB) | During development no usage charge while scaled to zero. From go-live **≈ USD 4–6/month** (≈ NOK 45–70 ⚠️ exchange rate) mostly idle; worst case ≈ USD 14–20 if always active | Leif: "Delay is not ok, keep APIs running". Free grant: 180,000 vCPU-s, 360,000 GiB-s, 2 M requests per subscription/month; an always-on replica uses 657,000 vCPU-s + 1,314,000 GiB-s/month. Rates for Norway East, the expected region (Azure Retail Prices API, 2026-12-23): idle vCPU USD 0.000003 per s, active vCPU 0.000024, memory 0.000003 per GiB-s (idle = active) – details in [ADR-0006](adr/0006-hosting-aca-and-swa.md). ⚠️ The grant is **per subscription** – shared with everything else in it, including tilsynsvakt/flaskeinnsamling if they run there. If they use it up, the API costs ≈ USD 6 mostly idle |
| Azure Static Web Apps Free | 0 | 100 GB bandwidth/month, 250 MB app size, 2 custom domains (verified on Learn quotas page) |
| Storage account (Tables + Blobs, Standard LRS) | a few NOK/month | Pay per GB + transactions. ⚠️ Unverified exact NOK prices – check the pricing calculator |
| Azure Container Registry | 0 extra | Decided: the siblings' shared registry `leifssharedacr` (≈ USD 5/month, already paid). Confirmed in #34: Basic tier, Norway East |
| Log Analytics | low | Pay per GB ingested; keep log level at Information, no Aspire dashboard in Azure |
| GitHub Actions | 0 | `site` is a **public** repo, and stays public (Leif, 2026-12-23): standard GitHub-hosted runners are free |

## Open questions for Leif

Status as of 2026-12-16 (third round of answers). Legend: ✅ Resolved · ⏸️ Deferred (decided later – in the named issue or at deploy time; the *default* is the starting point) · ❓ Open (blocks starting work).

**No open questions block Phase 0:** everything is resolved or deferred (5, 10, 11, 14 and 15 were settled on 2026-12-23). What remains for Azure is access and setup, not a decision: Leif's sign-in, the read-only checks in #34 and the setup in #5. Per the planning principle (§ 4), each feature is planned in detail when implementation starts (in its issue).

1. ✅ **Resolved – "TSK 2027".** Leif: "TSK 2027 = Tasta Skolekorps 2027." → The band's general website; "2027" names this generation of the site.
2. ✅ **Resolved – Domain & DNS.** Leif: "Dev team does, but existing site uses it for now." → The dev team controls DNS; the old site keeps apex/`www` until cutover. Pre-launch the new site runs on **`ny.tastaskolekorps.no` (SWA) + `api.tastaskolekorps.no` (ACA)**; at cutover `www` (+ apex redirect) moves to SWA while `api.` stays, so cookies remain same-site and logins survive. Cutover plan in [ADR-0007](adr/0007-frontend-api-communication-and-cookies.md) and backlog C1 (see 19, 20).
3. ⏸️ **Deferred to issue 28 – `tilsynsvakt.` subdomain.** Redirect `tilsynsvakt.tastaskolekorps.no` to `www.tastaskolekorps.no/tilsynsvakt`? *Default: yes, redirect; keep the hostname for printed links/Spond descriptions.*
4. ✅ **Resolved – Consolidation.** Leif: "Yes, but in separate features" → migrate both apps' data and archive the old repos, planned as **separate backlog features**: issue 18 (Tilsynsvakt data migration), issue 22 (Flaskeinnsamling data migration), and later issue 28 (redirects + archive repos + delete Azure resources). The feature ports (15–17, 19–21) do not include migration ([ADR-0014](adr/0014-consolidate-tilsynsvakt-flaskeinnsamling.md)).
5. ✅ **Resolved – Phase order.** Leif accepted the default (2026-12-23): Foundations → Info pages → Tilsynsvakt → Flaskeinnsamling → Media → Spond → Social (→ Decommission), numbered accordingly in § 4.
6. ✅ **Resolved – Spond scope.** Leif: "Personal admin account, reads everything, updates events for Tilsynsvakt. We accept the risk." → Personal Spond admin account (credentials as secrets); reads everything but stores only a minimal event index and the Spond ids needed for Tilsynsvakt invites; writes only create/update of Tilsynsvakt duty events; risk of the unofficial API accepted ([ADR-0010](adr/0010-spond-integration.md), Accepted). Bus factor: see 23.
7. ✅ **Resolved – Social media.** Leif: "FB, instagram and maybe TikTok for now." → Facebook Page Plugin + Instagram curated post embeds (+ profile link); TikTok creator-profile embed behind a feature flag. **Official embeds behind click-to-load, no Meta Graph/TikTok API** for now ([ADR-0015](adr/0015-social-media-and-external-embeds.md)). Account details: see 21.
8. ✅ **Resolved – Media visibility.** Leif: "Only youtube-videos and the likes should be public" → Only externally hosted video (YouTube and similar) can be Public. **All photos and uploaded files in Blob storage are Member-only (default) or Admin-only**; no public container; served via API auth check → ≤ 5 min SAS ([ADR-0005](adr/0005-file-storage-azure-blob.md)). ⏸️ Details deferred to issue 13 (Leif: "Media details when we get there"): who uploads, max file size (*default: Admins, 20 MB, photos only – no uploaded video*); see also 22.
9. ✅ **Resolved – Passwords.** Leif: "I provide passwords as github secrets." → Leif sets `MEMBER_PASSWORD` and `ADMIN_PASSWORD` as secrets in the GitHub environment `production`; the deploy workflow passes them as Aspire parameters into **ACA secrets** ([ADR-0008](adr/0008-cookie-auth-shared-passwords.md), [workflow.md § 2](workflow.md#2-deploy-on-merge-to-main)). Rotation = Leif updates the secret and re-runs deploy (everyone is logged out via the password-version claim). No per-person audit trail.
10. ✅ **Resolved – Tilsynsvakt guards use the shared Member password.** Leif accepted the default (2026-12-23): the separate Tilsynsvakt password goes away; the Spond event description contains the member password like today; standard login + mutation rate limits ([ADR-0008](adr/0008-cookie-auth-shared-passwords.md)).
11. ✅ **Resolved – Incident report (T10).** Leif accepted the default (2026-12-23): reports are stored and visible to Admin; email notification later.
12. ✅ **Resolved – Offline support.** Leif: "Offline support not needed." → T15 (Tilsynsvakt service worker/PWA) and F12 (Flaskeinnsamling embedded snapshots) are **not ported**.
13. ✅ **Resolved – Cold starts.** Leif: "Delay is not ok, keep APIs running." → ACA **`minReplicas = 1`** (always on, `maxReplicas = 1`). **Development override** (Leif, 2026-12-23: "During development we should set the minReplicas to 0 to save money"): `minReplicas = 0` now, cold starts accepted; **set back to 1 before go-live** (cutover, issue C1 / #32). Always on costs ≈ USD 4–6/month mostly idle (verified rates, ⚠️ grant sharing) – [ADR-0006](adr/0006-hosting-aca-and-swa.md), § 5. Table Storage is kept (no cold start of its own; the SQL free tier's auto-pause would re-introduce delay – [ADR-0004](adr/0004-data-store-azure-table-storage.md)).
14. ✅ **Resolved – Azure subscription, region, resource group and registry (2026-12-23).** Subscription: Leif's Visual Studio subscription with a monthly credit, also for production; he chose it knowing its limits ([ADR-0006](adr/0006-hosting-aca-and-swa.md#consequences)). Resource group: one of the site's own. Registry: the siblings' shared `leifssharedacr` in `rg-common`. Region – Leif: "Try to keep all resources in the same region unless it has a significant cost impact." → the same region as the shared registry, Norway East (confirmed in #34).
15. ✅ **Resolved – Naming.** Leif accepted the default (2026-12-23): .NET project prefix `Tsk.Site` (e.g. `Tsk.Site.Api`).
16. ✅ **Resolved – Historic content.** Leif: "Historic content comes from another site, lydenavtasta.no." → One-time scrape/import from lydenavtasta.no into WYSIWYG pages (issue 12). ⏸️ Details (which pages, images – stored media is Member-only, see 22 – who writes new content, what happens to lydenavtasta.no) are planned in issue 12.
17. ✅ **Resolved – Branching.** Leif: "Use PRs for all changes, will create ruleset for main." → Trunk-based: short-lived branches → PR → squash-merge into `main`; **no `dev`/`preview` branch**. Leif creates the `main` ruleset; required checks are listed in [workflow.md § 1](workflow.md#1-pr-checks).
18. ✅ **Resolved – QuestPDF licence.** Leif: "QuestPDF license??" → QuestPDF's **Community licence** is free for individuals and organisations with annual gross revenue under USD 1 M, and for qualifying non-profits regardless of revenue; no key, no watermark (verified on questpdf.com pricing FAQ, 2026-12-16). Not eligible: government/public-sector organisations and publicly traded companies. Tasta Skolekorps is a voluntary association far below USD 1 M ⚠️ (assumes the band is its own legal entity, not part of the municipality/school) → **Community licence**; set `QuestPDF.Settings.License = LicenseType.Community` at startup (issue 19).

### Questions raised by the answers (2026-12-16)

19. ✅ **Resolved – Pre-launch hostname.** Leif: "ny. is OK." → `ny.tastaskolekorps.no` until cutover, `api.tastaskolekorps.no` permanently. ⏸️ Cutover timing decided in issue C1 (*default: when Phase 1 is done and the board has approved the content*).
20. ✅ **Resolved – The existing site.** Leif: "nvm the current site." → No action beyond the DNS switch at cutover: no content backup, no redirect map for old URLs, no decommissioning by this project. Only web records (apex/`www`) change – leave other records (e.g. mail) untouched. Whether the DNS provider supports an apex ALIAS/ANAME is checked in issue C1 (fallback: web-forwarding for the apex).
21. ⏸️ **Deferred to issues 27/27b – Social account details.** Leif: "we can specify details on SoMe when implementing it." → Is Facebook a **Page**, is Instagram a professional account and who admins it, does a public, non-underage TikTok account exist? *Default: embeds only; TikTok off until an account exists.*
22. ⏸️ **Deferred to issues 13/27 – Public images and embed providers.** With "only YouTube public", public pages can't show any uploaded photo (historic photos, portraits, posters). Intended? Which providers count as "the likes"? *Default: strict – only band logo/design graphics shipped as static site assets; allow-list YouTube + Vimeo.*
23. ✅ **Resolved – Spond bus factor.** Leif: "Board members also have admin in Spond." → If the account owner leaves, another board member takes over the integration with their own admin account (or edits the events directly); secrets are replaced per the rotation runbook (issue 26) – [ADR-0010](adr/0010-spond-integration.md). Who owns the account is recorded with the board.
