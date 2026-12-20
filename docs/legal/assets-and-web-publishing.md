# Assets and web publishing (Unity tower defence, creator in Greece)

Seen 2026-12-20. Research by a compliance assistant, not a lawyer.
**How verified:** no page-fetch tool was available. Nothing below was read in full. "S" = search summary of the official page; "U" = unverified (forum, third party or general knowledge); "R" = checked in this repo. Re-read each licence at download time.

## Verdict
Feasible with conditions, at zero expected cost.
Use CC0 or OFL files in the public repo, keep their licences with them, and keep Asset Store, QAL, Pixabay and Sonniss raw files out of it.
The website needs a short privacy notice; no cookie banner is likely if nothing non-essential is stored (my assessment, confirm).

## Licences: asset sources
| Source | Licence | Commercial | Raw files in public repo? | Obligations / catches | Status, URL |
|---|---|---|---|---|---|
| Kenney (models, UI, fonts, audio) | CC0 on asset pages | Yes | Yes | No credit needed; do not use the Kenney logo | S https://kenney.nl/support |
| Quaternius | **Per kit: CC0 or QAL** | Yes | CC0: yes. **QAL: treat as no** | QAL bans redistributing files standalone, even free or modified; shipping them inside a game is allowed. It does not mention repos (my reading) | S https://quaternius.com/faq.html , https://quaternius.com/license.html |
| KayKit (models) | CC0 on the pack pages seen | Yes | Yes | Author asks not to resell unmodified copies | S https://kaylousberg.itch.io/kaykit-adventurers |
| Poly Haven, ambientCG (textures, HDRIs) | CC0 | Yes | Yes | Site logos and renders are not CC0 | S https://polyhaven.com/license , https://docs.ambientcg.com/license/ |
| Google Fonts and other OFL fonts | Mostly OFL (check each) | Yes, bundled | Yes | Ship copyright line and OFL text (repo **and** build); never sell the font alone; Reserved Font Names on modified versions | S https://openfontlicense.org/ofl-faq/ , https://developers.google.com/fonts/faq |
| Freesound | Per sound: CC0, CC-BY, CC-BY-NC | CC0, BY yes; NC no | CC0, BY yes | CC-BY needs credit. Use CC0 or BY only | S https://freesound.org/help/faq/ |
| incompetech (music) | CC BY 4.0 | Yes | Yes, with credit | Title, author, incompetech.com, licence link; state edits; credit also in trailer | S https://incompetech.com/music/royalty-free/faq.html |
| OpenGameArt | Per asset (CC0, CC-BY, OGA-BY, CC-BY-SA, GPL) | Varies | Varies | Take CC0 / CC-BY / OGA-BY; avoid SA and GPL art | U (forum) https://opengameart.org/forumtopic/licensing-a-game |
| Pixabay (sounds, music) | Pixabay Content License | Yes, in a larger work | **No** (standalone distribution banned; my reading) | Not CC0 | S https://pixabay.com/service/license-summary/ |
| Sonniss GDC bundle | Own licence (v2.0) | Yes, in projects | **No** | No supplying sounds as sounds; no AI training | S https://sonniss.com/gdc-bundle-license/ |
| Unity Asset Store (also free items) | Standard EULA, per asset | Yes, in builds | **No**, unless the asset's own licence allows | Easy to break by accident | U (forum) https://discussions.unity.com/t/open-sourcing-a-project-with-free-assets-downloaded-from-unity-asset-store/192755 |
| Mixamo (animations) | Adobe terms | Yes, in games | **No** raw files | | S/U https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html |

Licences differ per pack, and paid "Source/Extra" tiers may differ from free ones. CC0 gives no warranty and no trademark rights: skip assets that imitate known franchises.

## Public repo under MIT, and provenance
- MIT covers only what you own. Third-party files keep their own licence. CC0 may be committed; CC-BY and OFL may be committed with their notices, but are **not** relicensed as MIT.
- Add to README or a NOTICE file: "The MIT licence applies to the original code. Third-party assets are under their own licences; see THIRD_PARTY_NOTICES.md."
- Layout: `Assets/ThirdParty/<Source>/<Pack>/` with the pack's own licence .txt unchanged.
- One row per pack in `THIRD_PARTY_NOTICES.md`: pack, author, source URL, download date, version, free/paid tier, licence + link, folder, modifications, credit text.
- Add the row in the same commit as the files. Git history keeps a wrongly committed file; removing it needs a history rewrite.
- Restricted assets, if used at all: gitignore them and list where to get them. A fresh clone will then not build as shipped.
- Add an in-game Credits screen (or a page beside the build): WebGL visitors never see the repo. Required for CC-BY and OFL, a courtesy for CC0.
- Already in the repo (R): LiberationSans with its OFL text, and Unity's TextMesh Pro essentials under `Assets/TextMesh Pro/`. Unity's files fall under Unity terms (TMP: Unity Companion License, S https://unity.com/legal/licenses/unity-companion-license), not MIT. List both in the notices.
- README line "no external art" must be updated when assets land.
- AI-generated art or audio, if any: record tool and terms; copyright protection is uncertain (U).

## Unity Personal and the WebGL build
- **Threshold:** USD 200,000 "Total Finances" over the last 12 months; above it Personal may not be used at all (S https://unity.com/legal/editor-terms-of-service/software). Client work can bring the client's finances into the count; read the definition (U).
- **Splash screen:** Unity announced it is optional for Personal from Unity 6 (S https://unity.com/blog/unity-is-canceling-the-runtime-fee). Older manuals say otherwise and no longer apply to 6000.x. The splash screen is switched off in this project (R); either choice appears fine.
- **Publishing on your own site:** no restriction or fee found for distributing a Web build (absence of a finding, not a confirmation).
- **Public project files:** your own code and content remain yours. No ban found on publishing them (U). Never commit licence files (`.ulf`), account credentials or CI secrets. Do not present the site as endorsed by Unity.

## Website under GDPR (no accounts, no analytics)
**Repo state (R):** PlayerPrefs is used for sound (mute, volume) and interface (motion, UI scale) settings, which a Web build keeps in IndexedDB (`/idbfs`); no cookies. No UnityWebRequest or persistentDataPath use found; Unity Analytics off, engine diagnostics off, no cloud project ID. `submitAnalytics: 1` is set; `webGLDataCaching: 0` (the game files are not cached).

- **Hosting logs:** IP addresses are personal data where the operator has lawful means to identify (CJEU C-582/14, S https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX%3A62014CJ0582). GitHub Pages logs visitor IPs for security (S https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages). A public site is likely outside the household exemption.
- **Cookies and IndexedDB:** ePrivacy art. 5(3), in Greece Law 3471/2006 art. 4(5), covers any storage on the device, not only cookies. Consent is needed unless strictly necessary for a service the user explicitly asked for (S https://www.dpa.gr/el/enimerwtiko/thematikes_enotites/electronikesepikoinwnies/cookies/cookies_diadiktuo_cookies , https://www.edpb.europa.eu/system/files/2024-10/edpb_guidelines_202302_technical_scope_art_53_eprivacydirective_v2_en_0.pdf).
- **Unity caching:** Data Caching stores the `.data` file in IndexedDB (S https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-caching.html). It is a speed feature, so "strictly necessary" is arguable.

Zero-cost setup that avoids the question:
1. Keep **Data Caching off** (done; `WebGLBuilder` sets it). The settings in IndexedDB remain and are named in the page's privacy note.
2. Load the game only after a "Play" click, especially if the iframe points to another domain.
3. Self-host fonts, scripts and the trailer video. A YouTube or itch.io embed adds third-party cookies and may need consent (U).
4. Before launch, check browser DevTools on the deployed page: Application (cookies, IndexedDB, local and cache storage) and Network (no unexpected domains, including `unity3d.com`). Anything found goes in the notice.

**Privacy notice must say** (GDPR art. 13, from general knowledge, U): who you are and a contact email; what is processed (IP, user agent in server logs); purpose and basis (security and delivery, legitimate interest); recipients (the host, by name); transfers outside the EEA and safeguard (from the host's privacy statement); retention or how it is decided; rights including objection; right to complain to the Hellenic DPA (dpa.gr); what the game stores on the device, or that it stores nothing (only after step 4).

## Marketing law, business setup, paperwork
Out of scope. A non-commercial portfolio page plus a free game should not itself require business registration (U). If the site advertises paid services or earns money (ads, donations, sales), check registration and the mandatory identification details under PD 131/2003 art. 4 first (U, full text not seen https://www.lawspot.gr/nomothesia/pd-131-2003/arthro-4-proedriko-diatagma-131-2003-ypohreotika/).

## Costs
Assets, Unity Personal, GitHub Pages for a public repo: zero. No unavoidable cost found. Optional only: paid asset tiers, your existing domain or hosting.

## Open items for a professional
1. Lawyer: "Under Law 3471/2006 art. 4(5), may a browser game cache its own data file in IndexedDB without consent after the visitor clicks Play?" (only if caching stays on)
2. Lawyer: "For a personal portfolio with no sales, is a name and email enough identification, or do GDPR art. 13 or PD 131/2003 require a postal address?"
3. Accountant: "My site shows this project; at what point (offering services, donations, ads) must I register a business activity, and what contributions follow?"
