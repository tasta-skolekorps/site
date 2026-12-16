# ADR-0015: Social media and external video – official embeds behind click-to-load, no Meta/TikTok API (for now)

Status: Proposed (platforms confirmed by Leif 2026-12-16) · Date: 2026-12-16

## Context

Leif (2026-12-16): **"FB, instagram and maybe TikTok for now."** and **"Only youtube-videos and the likes should be public"** ([ADR-0005](0005-file-storage-azure-blob.md)). We need the band's social presence on the front page and public video, at ~0 cost, maintainable by volunteers, GDPR-friendly.

Facts checked on Meta/TikTok developer docs on 2026-12-16:

- **Facebook Page Plugin** embeds any public, unrestricted Facebook **Page** with a `timeline` tab showing recent posts (and an `events` tab). No app review or access token needed. It does *not* work for a personal profile or a group.
- **Instagram post embeds**: any public post/Reel has an **Embed** button producing HTML (`blockquote` + `embed.js`). No token needed. There is no official no-token widget for a whole profile/feed ⚠️ (only per-post).
- **Instagram API** (Graph): only for Instagram **professional** (Business/Creator) accounts. New setup "Instagram API with Instagram Login" / "Unified Login" works **without a linked Facebook Page**; the older "Facebook Login" setup requires a Page. An app serving only our own account needs **Standard Access** – no App Review or Business Verification (those are for Advanced Access). It still needs a Meta developer app, a login flow by an account admin and a token to store and refresh (⚠️ long-lived token lifetime/refresh rules not re-verified). The old Instagram Basic Display API for personal accounts is gone ⚠️ (deprecated Dec 2024, not re-verified).
- **TikTok**: official video embeds and **Creator Profile embeds** (profile card with up to 10 recent videos) via the share → Embed button or the oEmbed endpoint. Private and **underage accounts cannot be embedded**.
- All of these load third-party scripts/iframes that set cookies or track visitors (⚠️ exact cookies per provider not inventoried) → need consent before loading.

## Decision

1. **Embeds, not APIs, for Phase 6.** No Meta app, no TikTok developer app, no stored social tokens.
   - **Facebook:** Page Plugin (`timeline` tab) on the front page.
   - **Instagram:** profile link/button + a short admin-curated list of **featured post URLs** rendered with the official embed. Admin pastes a post URL; we store only the URL.
   - **TikTok ("maybe"):** behind a feature flag; Creator Profile embed if the band has a public, non-underage account (plan question 21 – details deferred to issue 27b).
   - **YouTube "and the likes"** (Vimeo …): media-library items of kind *external video* (provider + id); the only media that can be Public. Rendered via `youtube-nocookie.com` / provider player iframe.
2. **Click-to-load (two-click) consent.** Nothing third-party is loaded on page view. Each embed shows a local placeholder ("Vis innhold fra Facebook – dette laster inn informasjonskapsler fra Meta") with a link to the original; one click loads it, with an optional "remember my choice" stored in `localStorage` (no cookie banner needed for our own site).
3. **Allow-list** of embed providers (`facebook.com`, `instagram.com`, `tiktok.com`, `youtube-nocookie.com`, `player.vimeo.com` ⚠️ confirm list in issue 27 – plan question 22) enforced in three places: the API's URL validation, the HTML sanitiser (iframes in WYSIWYG pages only from the allow-list) and CSP `frame-src`/`script-src` in `staticwebapp.config.json`.
4. Backend: `Features/Social` only stores settings (Page URL, Instagram handle, featured post URLs, TikTok handle, enabled flags) – Admin-editable, Public-readable. No server-side calls to Meta/TikTok.

## Alternatives

| Option | Effort/cost | Pros | Cons | Verdict |
|--------|-------------|------|------|---------|
| **Official embeds + click-to-load** | Low, 0 NOK | No tokens, no app, no review; volunteers can maintain | Third-party scripts after consent; Instagram shows curated posts, not an automatic feed; styling limited | ✅ Chosen |
| Instagram API (Instagram Login, Standard Access) → server fetches latest posts, cache in Tables | Medium | Automatic "latest posts" feed in our own design, no third-party scripts | Requires professional account, Meta developer app, admin login flow, token refresh job + secret; Meta platform changes | Later option if curated posts are too much work |
| Graph API via Facebook Login (Page-linked) for FB + IG | Medium-high | One token for both | Needs IG linked to a Page, Page admin rights, Page token handling | ❌ Not now |
| Third-party feed widgets (e.g. SaaS aggregators) | Often paid/freemium | Nice feeds | Extra processor of visitor data, cost, lock-in | ❌ Rejected |
| Links/icons only | Lowest | No third parties | No content on the front page | Fallback |

## Consequences

- Phase 6 is small: one settings slice, placeholder component, CSP/sanitiser allow-list. Tests use the placeholder state only; no test loads real Meta/TikTok/YouTube scripts.
- Requires the band's Facebook presence to be a **Page** (not a group/profile) – confirmed when implementing issue 27 (plan question 21; Leif: "we can specify details on SoMe when implementing it").
- Moving to the Instagram API later needs a professional account and someone with admin rights to do the one-time login; tracked as a possible follow-up issue, not in the initial backlog.
- Privacy page must list Meta, TikTok and YouTube as third parties that load only after a click.
