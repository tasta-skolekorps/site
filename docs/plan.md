# Plan – TSK 2027 site

## 1. Goals

One website for Tasta Skolekorps that:

1. Presents the band publicly – info pages, history, news, social media and a media library.
2. Gives members (families/musicians) a shared login for member-only content and tools.
3. Gives the board/committees an admin area to edit content and run the band's operational tools.
4. **Absorbs the two existing tools** – [Tilsynsvakt](https://github.com/tasta-skolekorps/tilsynsvakt) (gym-hall guard roster) and [Flaskeinnsamling](https://github.com/tasta-skolekorps/flaskeinnsamling) (bottle collection fundraiser) – so there is one codebase, one login and one deployment.
5. Integrates with **Spond** (the band's member app): read and index events, and create/update events.
6. Costs as close to **0 NOK/month** as possible, and is maintainable by volunteers.

### Non-goals (for now)

- Per-person user accounts, self-service registration or payments.
- Multiple environments (no staging): **production only**, deploy on merge to `main`.
- Replacing Spond as the member register or communication channel.

## 2. Roles

| Role | Authentication | Can do |
|------|---------------|--------|
| **Public** | None | Read public pages, public media, public social feed, public parts of Tilsynsvakt/Flaskeinnsamling (e.g. rode map, family info page) |
| **Member** | Cookie, issued after entering the **shared member password** | Everything Public can + member-only pages/media, Tilsynsvakt sign-up/swap/sign-off/checklist, member event calendar (from Spond index) |
| **Admin** | Cookie, issued after entering the **separate admin password** | Everything Member can + WYSIWYG page editor, media upload/management, Tilsynsvakt admin (guards, duties), Flaskeinnsamling admin (season, assignments, reception, PDF, import/export), Spond sync/write actions |

Admin implies Member. Details in [architecture.md § Auth](architecture.md#6-authentication-and-authorization) and [ADR-0008](adr/0008-cookie-auth-shared-passwords.md).

## 3. Feature inventory

### 3.1 New site features

| Area | Feature | Role |
|------|---------|------|
| Info pages | Static/historic pages (history, about, contact, join the band, conductors, concerts archive …) rendered from stored HTML | Public / Member (per page visibility flag) |
| Info pages | **WYSIWYG editor** in admin: create/edit/publish/unpublish pages, slug, title, visibility, menu order, images from media library, revision history | Admin |
| Media library | Albums, photos (and possibly video), upload, thumbnails, captions, public vs member-only visibility | Public/Member read, Admin write |
| Social media | Show the band's social media (Facebook / Instagram – ⚠️ to confirm) on the front page; links/share buttons | Public |
| Spond – read | Scheduled read of Spond events for the band group, stored as an **index** in our data store; event calendar / "what's on" lists on the site | Member (Public for explicitly public events?) |
| Spond – write | Create/update Spond events from the site (generalising Tilsynsvakt's one-way roster sync, e.g. Flaskeinnsamling reception duties) | Admin (triggered) / scheduled |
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
| T10 | Incident report form | – | **No submission yet; delivery not decided** (open question) |
| T11 | Admin: list/create/update/deactivate guards | Admin key / Basic | Becomes **Admin** cookie |
| T12 | Admin: duty list and totals, upsert duty | Admin | Admin |
| T13 | Shift calendar rules: periods (01.09–28.11, 05.01–18.06), closed ranges, Mon = board, Tue–Thu = parents, Fri none | Config | Config/admin-editable |
| T14 | One-way **Spond sync** of the roster (create/update/replace owned events, guardian invites, 48 h reminder, manual-event skip, dry-run default) every 15 min 06–23 Oslo | GitHub Action | Moves into the Spond integration module ([ADR-0010](adr/0010-spond-integration.md)) |
| T15 | Offline app shell (service worker) for use on a phone in the hallway | – | Keep as PWA capability for this feature (open question) |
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
| F12 | Offline/embedded fallback snapshot of data on public pages | Public | Probably not needed once on one site (open question) |
| F13 | Calendar rules: 3 collections/season, Wednesday 17:00–20:30, handout Monday ≥ 2 weeks before, notices that week; flag non-Wednesday dates | Data/validation | Domain validation |
| F14 | (Manual, agent-assisted today) Rode assignment by vicinity/mailbox count with Geonorge geocoding; reading Spond lessons to avoid reception slot conflicts | Agent/manual | Candidate for later admin tooling via Spond index |

Privacy rules to keep: only names stored; never addresses, birth dates or parent contact info; mailbox counts admin-only.

## 4. Phased roadmap

Each phase is a GitHub milestone; each row in [workflow.md § Backlog](workflow.md#5-proposed-initial-backlog) is one issue.

| Phase | Name | Outcome | Exit criteria |
|-------|------|---------|---------------|
| 0 | **Foundations** | Repo scaffold (API, web, Aspire AppHost/ServiceDefaults, test projects), PR checks, deploy on merge, custom domains, Member/Admin login, design shell | Empty site with login deployed to production via `main`; all PR checks green |
| 1 | **Info pages + WYSIWYG** | Public/member pages rendered from storage, admin editor, menu, historic content migrated | Board can edit and publish pages without a developer |
| 2 | **Media library** | Albums, upload, thumbnails, public/member visibility, insert into pages | Admin can upload photos and use them in pages |
| 3 | **Tilsynsvakt** | T1–T13, T15–T16 ported; data migrated from tilsynsvakt table; old site redirects | Guards use the new site; old frontend retired |
| 4 | **Flaskeinnsamling** | F1–F13 ported; season data migrated; old pages redirect | Next collection run from the new site |
| 5 | **Spond integration** | Read + index Spond events (calendar), move Tilsynsvakt sync (T14) into site, general "create/update Spond event" capability | Spond sync runs from this repo; old sync workflow disabled |
| 6 | **Social media** | Social feed/embeds on front page | Front page shows latest posts |
| 7 | **Decommission** | Archive `tilsynsvakt` and `flaskeinnsamling` repos and their Azure resources | Only one app in Azure |

Phases 1–2 and 3–4 can run in parallel once Phase 0 is done. The Tilsynsvakt/Flaskeinnsamling ports (3–4) are mostly "re-platforming" of working, tested code and should be cheap; ordering them before or after 1–2 is an open question.

## 5. Cost target

| Resource | Expected cost | Basis |
|----------|---------------|-------|
| Azure Container Apps (Consumption, scale to zero, 0.25 vCPU / 0.5 GiB) | ~0 | Free grant: 180,000 vCPU-s, 360,000 GiB-s, 2 M requests per subscription/month (verified on Azure pricing page). ⚠️ The grant is **per subscription** – shared with tilsynsvakt/flaskeinnsamling until they are retired |
| Azure Static Web Apps Free | 0 | 100 GB bandwidth/month, 250 MB app size, 2 custom domains (verified on Learn quotas page) |
| Storage account (Tables + Blobs, Standard LRS) | a few NOK/month | Pay per GB + transactions. ⚠️ Unverified exact NOK prices – check the pricing calculator |
| Azure Container Registry | 0 extra | Reuse shared `leifssharedacr` in `rg-common` (Basic ≈ USD 5/month already paid by sibling apps) |
| Log Analytics | low | Pay per GB ingested; keep log level at Information, no Aspire dashboard in Azure |
| GitHub Actions | 0 if within plan minutes | ⚠️ `site` is a **private** repo: Actions minutes count against the org plan (public repos are free). Confirm org plan |

## Open questions for Leif

Decisions I need from you. Proposed defaults in *italics* – if you agree, just say "defaults OK".

1. **What exactly is "TSK 2027"?** The band's general website, or a site for a specific 2027 event/anniversary? Affects content, lifetime and domain. *Default: general band website; "2027" = this generation of the site.*
2. **Domain & DNS.** Who controls `tastaskolekorps.no` DNS, and what is on the apex/`www` today? *Default: `www.tastaskolekorps.no` → SWA, `api.tastaskolekorps.no` → Container App, apex redirects to `www`.* (Required for the cookie approach in [ADR-0007](adr/0007-frontend-api-communication-and-cookies.md).)
3. **Existing subdomains.** `tilsynsvakt.tastaskolekorps.no` exists. Should it redirect to `www.tastaskolekorps.no/tilsynsvakt` after Phase 3? *Default: yes, redirect; keep the hostname for printed links/Spond descriptions.*
4. **Consolidation.** OK to migrate the Tilsynsvakt and Flaskeinnsamling data into this site and archive the old repos (Phase 7)? *Default: yes.*
5. **Phase order.** Port Tilsynsvakt/Flaskeinnsamling first (proven features, quick win) or info pages/media first (new value)? *Default: Foundations → Info pages → Tilsynsvakt → Flaskeinnsamling → Media → Spond → Social.*
6. **Spond scope.** Which Spond data may we read and index (events only? attendance? members/guardians – personal data)? Which events should the site create/update (Tilsynsvakt duties, Flaskeinnsamling reception, concerts…)? Which Spond account do we use, and do you accept the risk of an **unofficial API** ([ADR-0010](adr/0010-spond-integration.md))? *Default: events of group "Tasta Skolekorps - Medlemmer" only; no member data persisted beyond what Tilsynsvakt already uses; dedicated service account.*
7. **Social media.** Which platforms (Facebook page, Instagram)? Embeds (simple, but third-party cookies → consent banner) or server-side fetch via Meta Graph API (needs app review/tokens)? *Default: start with links + Facebook Page Plugin embed behind a consent click.*
8. **Media library & consent.** Photos of children need guardian consent (GDPR). Who uploads? Should most media be member-only by default? Video needed (storage/bandwidth cost)? *Default: photos only, member-only by default, public per album by admin decision, max 20 MB per file.*
9. **Passwords.** One shared Member password and one shared Admin password – who holds them, how are they rotated (rotating logs everyone out)? Is an audit trail ("who edited this page") needed? *Default: stored as GitHub Actions secrets + ACA secrets, rotated yearly at season start; no per-person audit.*
10. **Tilsynsvakt auth change.** Today guards use an `X-Api-Key` in `localStorage`, and the password is written into Spond event descriptions. Moving to the Member cookie means guards use the common member password. OK? *Default: yes – Spond description will contain the member password like today.*
11. **Incident report (T10).** Where should submitted incident reports go (email to board, stored for admin)? *Default: stored, visible to Admin, email notification later.*
12. **Offline support.** Keep offline/PWA support for Tilsynsvakt (phone in the hallway) and Flaskeinnsamling (embedded snapshots)? *Default: PWA app-shell caching for the Tilsynsvakt pages only.*
13. **Cold starts.** Scale-to-zero means a few seconds' delay for the first request after idle. Acceptable, or pay for `minReplicas = 1` (~USD 10–15/month idle, ⚠️ unverified estimate)? *Default: accept cold starts.*
14. **Azure.** Same subscription as the sibling apps, region `norwayeast`, new resource group `rg-site-prod`, reuse `leifssharedacr`? *Default: yes.*
15. **Naming.** .NET project prefix `Tsk.Site` (e.g. `Tsk.Site.Api`)? *Default: yes.*
16. **Historic content.** Is there an existing site or documents to migrate for the historic pages? Who writes content?
17. **Branching.** The sibling repos use Squad's `dev`/`preview`/`main` workflow. You asked for production only – OK to use trunk-based development with short-lived branches → PR → squash-merge into `main` (no `dev` branch)? *Default: yes.*
18. **QuestPDF licence.** QuestPDF's Community licence is free for organisations under USD 1 M revenue (⚠️ verify current terms) – fine for the band? *Default: yes, keep QuestPDF.*
