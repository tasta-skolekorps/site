# Plan – TSK 2027 site

## 1. Goals

One website for Tasta Skolekorps that:

1. Presents the band publicly – info pages, history, news, social media and a media library.
2. Gives members (families/musicians) a shared login for member-only content and tools.
3. Gives the board/committees an admin area to edit content and run the band's operational tools.
4. **Absorbs the two existing tools** – [Tilsynsvakt](https://github.com/tasta-skolekorps/tilsynsvakt) (gym-hall guard roster) and [Flaskeinnsamling](https://github.com/tasta-skolekorps/flaskeinnsamling) (bottle collection fundraiser) – so there is one codebase, one login and one deployment.
5. Integrates with **Spond** (the band's member app): read and index events, and create/update Tilsynsvakt duty events.
6. Costs as close to **0 NOK/month** as possible, and is maintainable by volunteers.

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
| Info pages | Static/historic pages (history, about, contact, join the band, conductors, concerts archive …) rendered from stored HTML | Public / Member (per page visibility flag) |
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
| 0 | **Foundations** | Repo scaffold (API, web, Aspire AppHost/ServiceDefaults, test projects), PR checks, deploy on merge, pre-launch custom domains (`ny.`/`api.`; old site keeps `www`), Member/Admin login, design shell | Empty site with login deployed to production via `main` on `ny.tastaskolekorps.no`; all PR checks green |
| 1 | **Info pages + WYSIWYG** | Public/member pages rendered from storage, admin editor, menu, historic content migrated | Board can edit and publish pages without a developer |
| 2 | **Media library** | Albums, upload, thumbnails, Member/Admin visibility for stored media, public external video, insert into member pages | Admin can upload photos and use them in member pages; anonymous users cannot reach any stored file |
| 3 | **Tilsynsvakt** | T1–T13, T15–T16 ported; data migration as a **separate feature** (issue 18) | Guards use the new site (old frontend shows a "moved" notice until the redirect in Phase 7) |
| 4 | **Flaskeinnsamling** | F1–F13 ported; season data migration as a **separate feature** (issue 22) | Next collection run from the new site |
| 5 | **Spond integration** | Read + index Spond events (calendar), move Tilsynsvakt sync (T14) into site, admin "sync now"/dry-run, credential rotation runbook | Spond sync runs from this repo; old sync workflow disabled |
| 6 | **Social media** | Facebook + Instagram embeds (TikTok maybe) behind click-to-load | Front page shows the Page timeline and featured posts |
| 7 | **Decommission** | Redirect old URLs, then archive `tilsynsvakt` and `flaskeinnsamling` repos and their Azure resources (separate feature, issue 28) | Only one app in Azure |

Phases 1–2 and 3–4 can run in parallel once Phase 0 is done. The Tilsynsvakt/Flaskeinnsamling ports (3–4) are mostly "re-platforming" of working, tested code and should be cheap; ordering them before or after 1–2 is an open question.

## 5. Cost target

| Resource | Expected cost | Basis |
|----------|---------------|-------|
| Azure Container Apps (Consumption, scale to zero, 0.25 vCPU / 0.5 GiB) | ~0 | Free grant: 180,000 vCPU-s, 360,000 GiB-s, 2 M requests per subscription/month (verified on Azure pricing page). ⚠️ The grant is **per subscription** – shared with tilsynsvakt/flaskeinnsamling until they are retired |
| Azure Static Web Apps Free | 0 | 100 GB bandwidth/month, 250 MB app size, 2 custom domains (verified on Learn quotas page) |
| Storage account (Tables + Blobs, Standard LRS) | a few NOK/month | Pay per GB + transactions. ⚠️ Unverified exact NOK prices – check the pricing calculator |
| Azure Container Registry | 0 extra if shared | Registry decided at first deployment (question 14); e.g. reusing the siblings' shared Basic ACR (≈ USD 5/month already paid) |
| Log Analytics | low | Pay per GB ingested; keep log level at Information, no Aspire dashboard in Azure |
| GitHub Actions | 0 if within plan minutes | ⚠️ `site` is a **private** repo: Actions minutes count against the org plan (public repos are free). Confirm org plan |

## Open questions for Leif

Decisions I need from you. Proposed defaults in *italics* – if you agree, just say "defaults OK".

1. **What exactly is "TSK 2027"?** The band's general website, or a site for a specific 2027 event/anniversary? Affects content, lifetime and domain. *Default: general band website; "2027" = this generation of the site.*
2. ✅ **Resolved – Domain & DNS.** Leif: "Dev team does, but existing site uses it for now." → The dev team controls DNS; the old site keeps apex/`www` until cutover. Pre-launch the new site runs on **`ny.tastaskolekorps.no` (SWA) + `api.tastaskolekorps.no` (ACA)**; at cutover `www` (+ apex redirect) moves to SWA while `api.` stays, so cookies remain same-site and logins survive. Cutover plan in [ADR-0007](adr/0007-frontend-api-communication-and-cookies.md) and backlog C1. Follow-ups: questions 19, 20.
3. **Existing subdomains.** `tilsynsvakt.tastaskolekorps.no` exists. Should it redirect to `www.tastaskolekorps.no/tilsynsvakt` after Phase 3? *Default: yes, redirect; keep the hostname for printed links/Spond descriptions.*
4. ✅ **Resolved – Consolidation.** Leif: "Yes, but in separate features" → migrate both apps' data and archive the old repos, planned as **separate backlog features**: issue 18 (Tilsynsvakt data migration), issue 22 (Flaskeinnsamling data migration), and later issue 28 (redirects + archive repos + delete Azure resources). The feature ports (15–17, 19–21) do not include migration ([ADR-0014](adr/0014-consolidate-tilsynsvakt-flaskeinnsamling.md)).
5. **Phase order.** Port Tilsynsvakt/Flaskeinnsamling first (proven features, quick win) or info pages/media first (new value)? *Default: Foundations → Info pages → Tilsynsvakt → Flaskeinnsamling → Media → Spond → Social.*
6. ✅ **Resolved – Spond scope.** Leif: "Personal admin account, reads everything, updates events for Tilsynsvakt. We accept the risk." → Personal Spond admin account (credentials as secrets); reads everything but stores only a minimal event index and the Spond ids needed for Tilsynsvakt invites; writes only create/update of Tilsynsvakt duty events; risk of the unofficial API accepted. Bus factor, 2FA fragility, rotation and GDPR consequences recorded in [ADR-0010](adr/0010-spond-integration.md) (Accepted). Follow-up: question 23.
7. ✅ **Resolved – Social media.** Leif: "FB, instagram and maybe TikTok for now." → Facebook Page Plugin + Instagram curated post embeds (+ profile link); TikTok creator-profile embed behind a feature flag. **Official embeds behind click-to-load, no Meta Graph/TikTok API** for now (the Instagram API would need a professional account, a Meta app and token refresh) – [ADR-0015](adr/0015-social-media-and-external-embeds.md). Follow-up: question 21.
8. ✅ **Resolved – Media visibility.** Leif: "Only youtube-videos and the likes should be public" → Only externally hosted video (YouTube and similar) can be Public. **All photos and uploaded files in Blob storage are Member-only (default) or Admin-only**; no public container; served via API auth check → ≤ 5 min SAS ([ADR-0005](adr/0005-file-storage-azure-blob.md)). Still open from the original question: who uploads, max file size (*default: Admins, 20 MB, photos only – no uploaded video*). Follow-up: question 22.
9. **Passwords.** One shared Member password and one shared Admin password – who holds them, how are they rotated (rotating logs everyone out)? Is an audit trail ("who edited this page") needed? *Default: stored as GitHub Actions secrets + ACA secrets, rotated yearly at season start; no per-person audit.*
10. **Tilsynsvakt auth change.** Today guards use an `X-Api-Key` in `localStorage`, and the password is written into Spond event descriptions. Moving to the Member cookie means guards use the common member password. OK? *Default: yes – Spond description will contain the member password like today.*
11. **Incident report (T10).** Where should submitted incident reports go (email to board, stored for admin)? *Default: stored, visible to Admin, email notification later.*
12. **Offline support.** Keep offline/PWA support for Tilsynsvakt (phone in the hallway) and Flaskeinnsamling (embedded snapshots)? *Default: PWA app-shell caching for the Tilsynsvakt pages only.*
13. **Cold starts.** Scale-to-zero means a few seconds' delay for the first request after idle. Acceptable, or pay for `minReplicas = 1` (~USD 10–15/month idle, ⚠️ unverified estimate)? *Default: accept cold starts.*
14. ⏸️ **Deferred – Azure subscription, region, resource group (and registry reuse).** Leif: "Ask when deploying." → Decide at the first deployment; issue 5 starts by asking Leif. Docs use no fixed values – any names (e.g. sibling `leifssharedacr`/`rg-common`) are examples only.
15. **Naming.** .NET project prefix `Tsk.Site` (e.g. `Tsk.Site.Api`)? *Default: yes.*
16. **Historic content.** Is there an existing site or documents to migrate for the historic pages? Who writes content?
17. **Branching.** The sibling repos use Squad's `dev`/`preview`/`main` workflow. You asked for production only – OK to use trunk-based development with short-lived branches → PR → squash-merge into `main` (no `dev` branch)? *Default: yes.*
18. **QuestPDF licence.** QuestPDF's Community licence is free for organisations under USD 1 M revenue (⚠️ verify current terms) – fine for the band? *Default: yes, keep QuestPDF.*
### New questions raised by the answers (2026-12-16)

19. **Pre-launch hostname and cutover timing.** OK to use `ny.tastaskolekorps.no` for the new frontend until cutover (and `api.tastaskolekorps.no` permanently)? When do we switch `www` – after Phase 1 (info pages + historic content), or later? *Default: yes to `ny`/`api`; cut over when Phase 1 is done and the board has approved the content.*
20. **The existing site.** What is it (platform/host, who pays), which records does it use (apex, `www`, mail-related records we must not break – MX/SPF ⚠️), and what happens to it after cutover? Does the DNS provider support an apex ALIAS/ANAME (needed to host the apex on SWA)? *Default: migrate content in issue 12, keep the old site running 1–2 weeks after cutover for rollback, take a backup, then cancel; no permanent `gammel.` hostname.*
21. **Social accounts.** Is the band's Facebook presence a **Page** (the Page Plugin can't show groups/profiles)? Is Instagram a professional (Business/Creator) account, and who admins it (only relevant if we later move to the Instagram API)? Does a TikTok account exist, and is it public and not registered as underage (otherwise it can't be embedded)? *Default: embeds only; TikTok off until an account exists.*
22. **Public images and embed providers.** With "only YouTube public", public pages can't show any uploaded photo – including historic photos, conductor portraits or concert posters. Is that intended? Which providers count as "the likes" (YouTube, Vimeo, …)? *Default: strict – only band logo/design graphics shipped as static site assets; allow-list YouTube + Vimeo.*
23. **Spond account owner.** Whose personal account is used, and who is the backup person for rotation? Can a group admin edit Spond events created by another admin (needed if the account is replaced) ⚠️? *Default: owner recorded with the board; rotation runbook in issue 26.*
