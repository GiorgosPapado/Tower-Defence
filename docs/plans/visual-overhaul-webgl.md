# Plan: Visual and UX overhaul, playable WebGL showcase

Form: full. This plan needs new design decisions (render pipeline, colour space, third-party assets, presentation architecture). It touches the build path the trained policy runs on. It also produces a public artifact with claims about the AI.

## Approval and agreed defaults (2026-12-20)
The user approved the whole plan, including the asset downloads (Kenney packs and one CC0 Quaternius character pack), and asked for it to be finished. These override anything below that differs.
- Public AI claims: option (b), no numbers; README and `docs/evaluation.md` are marked as describing the earlier game version.
- 1x/2x speed control: yes. Music: one CC0 loop. Mobile: trailer and screenshots only. Trailer is hosted on the website, not committed.
- Quaternius: CC0 kits only, never QAL. Add `THIRD_PARTY_NOTICES.md`; state that MIT covers only the original code (`docs/legal/assets-and-web-publishing.md`).
- WebGL: turn browser data caching (`webGLDataCaching`) off.
- Art direction (refined 2026-12-20): detailed stylized. Animated enemies (walk, death), turret recoil, rich environment (trees, rocks, props, textured ground), soft shadows; the browser build and size budget stay. Palette: darker and mature, not childish (desaturated dusk, dark metal, emissive accents), with gameplay elements still readable; applies to UI too.
- Sign-off points (Phases 2 and 4) do not block: save screenshots for the user and continue.
- Accepted deviation (user, 2026-12-20): the headless cost target (+10%) is not met and the slower training runs are accepted. About +30% was measured for phases 0-6 when this was accepted; the Phase 7 re-measurement was +13% (1.66 s against 1.47 s in the full suite). Game results are unchanged by the goldens. See `docs/evaluation/visual-baseline.md`.
- Git (user instruction, 2026-12-20): after each phase passes, commit and push without asking, and merge wherever the guards allow. Work goes on `feature/visual-overhaul`; the user has also allowed merging into `main` (branch guard turned off for this repo in `.claude/mlforge.json`). Per the user (2026-12-20), run tests every 3 phases: after Phase 3, after Phase 6, and once more at the end of Phase 7. This overrides the per-phase test criteria below. Other phases merge once they compile and build. Run the whole suite against the Phase 0 goldens (never re-record them to make it pass) and bisect by phase commit if something differs. Never force-push; never commit `.claude/`.

## Objective
The game sits at the centre of the user's website, so it should look and play like a finished, professionally designed product. The art direction is stylized low-poly, using CC0 packs with our own palette, lighting, shadows, VFX, audio and a designed UI. Visitors play it in the browser from an iframe-embeddable static WebGL build. Where WebGL is not available (mobile, old GPUs) they get a trailer and screenshots instead. **Gameplay must not change by a single bit.** That covers simulation results, node slot layout, observations, prices, waves and the shipped policy. Multiplayer is not designed here (see the last section).

## Reuse Audit
- `Assets/Editor/SceneBuilder.cs` stays the single assembler (scene, prefabs, waves). The new art is assembled by a new editor class that SceneBuilder calls, so SceneBuilder does not grow. Balance constants and `Corners`/`PathCells` are reused as they are.
- `docs/plans/harder-game-ci-webgl.md` phase 4 (`Assets/Editor/WebGLBuilder.cs`, `pages.yml`, Pages deploy) is reused as written here, with one change: use Gzip plus `webGLDecompressionFallback` instead of `Disabled` compression (see Design).
- `Shop.Select*`, `BuildManager.CanBuild/HasMoney/SelectTurretToBuild`, `PlayerStats`, `WaveSpawner.SkipCountdown`, `Paused.Toggle`, `BuilderController.Toggle/ShownLabel/PolicyName`, `GameOver.Retry` and `Enemies.HealthBar` are the UI hooks, reused read-only.
- `EpisodeRunner` + `EpisodeResult` (IEquatable) + `SimClock` are reused for a new golden simulation fingerprint. The existing determinism tests (`AiPlayTests`) only compare run A with run B. They cannot detect a change made by the visuals.
- Missing today (checked in code): start/title screen, tooltips, range preview, turret info panel, game-speed control (only pause exists), hotkeys for the shop, audio, post-processing, VFX beyond one impact burst, a WebGL template, media for the website.
- Out of scope: **turret upgrade and sell**. They change the action space and economy and would invalidate the policy. If wanted, they need their own plan with retraining.

## Design decisions
1. **URP instead of Built-in.** Reasons: bloom, tonemapping and colour grading come built in (Built-in would need the legacy Post Processing v2 package); the SRP Batcher cuts CPU cost for many small low-poly meshes, and WebGL is CPU-bound; shader stripping is better; Built-in is on Unity's deprecation path (exact status in 6000.6 to be verified in the release notes). Costs: a larger runtime and shader variants on WebGL. Gate: Phase 1 measures the WebGL size of the current scene under Built-in and under URP. If URP adds more than 4 MB transferred, stop and decide again with the user. URP settings: one Forward renderer for WebGL; Simple Lit or Lit (whichever is cheaper on GPU) for opaque; main-light shadows with 1 cascade at 2048, soft, distance about 60; no SSAO, no additional-light shadows, no MSAA above 4x; FXAA or SMAA Low; post limited to Bloom, Tonemapping (Neutral or ACES), Colour Adjustments and Vignette.
2. **Linear colour space** (WebGL2 supports it). The palette is redefined in linear space anyway. WebGL1 is gone in Unity 6, and WebGPU (experimental) is not used.
3. **Gameplay and presentation are separated.** Gameplay scripts (`Bullet`, `Turret`, `Enemies`, `EnemyMovement`, `WaveSpawner`, `BuildManager`, `PlayerStats`, `GameManager`, `AI/*`) keep their logic. The only allowed change is additive static events (`GameEvents`: EnemyKilled, EnemyLeaked, TurretBuilt, ShotFired, WaveStarted, MoneyChanged), raised after the existing logic runs. Presentation components only listen. They never write game state, never call `UnityEngine.Random` in ways that affect the sim (the sim uses `System.Random`; keep it that way), and never add colliders. This is also the cheap choice that keeps multiplayer possible later.
4. **Physical invariants for art swaps.** These fields stay identical: the enemy root (Capsule collider, `Enemy` tag, root scale: missile `OverlapSphere` hits depend on them); the node transform, name, BoxCollider size and position (slot order uses distance, name and position); the turret `FirePoint` world offset (bullet travel time) and `partToRotate`; the waypoints and spawn. New models are child visuals with no colliders. The root renderer is disabled, not removed, wherever a script reads it. `Node` hover highlight moves to a small presentation component.
5. **Headless safety.** One `Presentation.Active` flag, false when `Application.isBatchMode` (and when `SystemInfo.graphicsDeviceType == Null`), turns off VFX, audio, animators and camera effects, so training wall time does not grow. One PlayMode test forces it on to check that presentation runs without exceptions.
6. **Art catalog with fallback.** `Assets/Art/ArtCatalog.asset` (a ScriptableObject) maps roles (tile.straight/corner, node, decor, turret.std/mis/las base and head, enemy.*, ui icons, sfx.*) to prefabs and clips. Without a catalog or with a missing entry, the assembler falls back to today's primitives. CI and core builds keep working, and before/after screenshots are easy to make.
7. **Assets.** Primary pack: Kenney *Tower Defense Kit* (tiles, towers, details). Enemies: Quaternius animated low-poly characters or monsters. UI: Kenney *UI Pack*. Font: Kenney *Fonts*. Audio: Kenney *Impact/Interface/Sci-fi Sounds*. Optional music: one CC0 loop. Use FBX (no glTF package). Commit only the curated files we use into `Assets/ThirdParty/<Pack>/` with the pack's own licence file. `docs/third-party-assets.md` records per pack: author, URL, version/date, licence, archive SHA-256 and files used. Budget: at most 25 MB added to the repo, no LFS. **Downloads happen only after the user approves the pack list.**
8. **Audio** is gated by the start click (browsers block autoplay). It uses a pooled `AudioManager` with a per-clip rate limit (hits and the laser can fire dozens of times a second), plus mute and volume controls stored in PlayerPrefs.
9. **Scene flow.** A new `Title` scene sits at build index 0. `Main` stays loadable by name, so the tests and `EpisodeRunner` are untouched. "Watch the AI play" sets a static `LaunchOptions.WatchAi` flag. A bootstrap in `Main` reads it and calls `BuilderController.Enabled = true`, so the AI code does not change.
10. **WebGL hosting.** The build is a static folder. A custom template provides a branded poster, a "Click to play" gate (the loader is fetched only on click, which saves bandwidth for visitors who only scroll), a progress bar and a fullscreen button. It captures the wheel event so the page does not scroll, offers `?embed=1` for iframe use, and shows the trailer and screenshots when WebGL2 is missing or on mobile. Compression is Gzip with decompression fallback, because it works on GitHub Pages and on any static host. Brotli is optional when the host sends the right headers.

## File Structure
```
Assets/Editor/SceneBuilder.cs            MOD  call ArtAssembler, URP shaders, Title scene in build list
Assets/Editor/ArtAssembler.cs            NEW  tiles, decor, model swaps, VFX prefabs, lighting/volume, from ArtCatalog
Assets/Editor/UiBuilder.cs               NEW  HUD, build bar, panels, title screen (moved out of SceneBuilder)
Assets/Editor/WebGLBuilder.cs            NEW  (from harder-game plan, phase 4) + size report
Assets/Editor/MediaCapture.cs            NEW  seeded screenshot set; optional Recorder trailer
Assets/Art/ArtCatalog.cs + .asset        NEW  role -> asset map
Assets/Art/Palette, URP assets, Volume   NEW
Assets/ThirdParty/<Pack>/...             NEW  curated CC0 files + licence
Assets/Scripts/GameEvents.cs             NEW  static events; one-line raises added in Enemies, BuildManager, Turret, WaveSpawner, PlayerStats
Assets/Scripts/Presentation/*.cs         NEW  Presentation flag, VFX/Audio managers, NodeHighlight, RangeRing, GhostPreview,
                                              TurretInfoPanel, BuildBar, Toasts, SpeedControl, TitleMenu, LaunchOptions, PerfProbe
Assets/Scripts/Node.cs, Paused.cs        MOD  highlight via presentation; info-panel event on occupied node; resume to chosen speed
Assets/Scenes/Title.unity                NEW  (generated)
Assets/WebGLTemplates/Showcase/          NEW  index.html, loader gate, fallback
Assets/Tests/PlayMode/SimulationFingerprintTests.cs + Golden/sim_fingerprint.json  NEW
Assets/Tests/PlayMode/PresentationTests.cs, Assets/Tests/EditMode/ArtInvariantTests.cs  NEW
Packages/manifest.json                   MOD  com.unity.render-pipelines.universal (+ com.unity.recorder, editor only, optional)
ProjectSettings/*                        MOD  URP asset, Linear, WebGL template/compression, quality tier
docs/third-party-assets.md, docs/media/, docs/website-embed.md   NEW
README.md, docs/case-study.md            MOD  screenshots, live link, verified claims only
```

## Contracts Touched
No data or model contract. **The policy contract is pinned unchanged**: observation layout, slot order, action space, `layoutHash`. Platform: WebGL2 desktop browsers (Chrome, Edge, Firefox, Safari 17+) join Windows editor/batch. Mobile gets the fallback only unless decided otherwise. Licensing: a third-party asset register is added.

## Acceptance Criteria (global)
- [ ] **Sim fingerprint unchanged.** `SimulationFingerprintTests` replays fixed (policy, seed) pairs through `EpisodeRunner`: trained seed 4, Heuristic seed 1, `RandomPolicy(5004)` seed 4, and one Random run with missiles allowed, which covers `OverlapSphere`. Each `EpisodeResult` must equal the golden recorded in Phase 0 on the pre-change commit. Run after every phase.
- [ ] `ArtInvariantTests` (EditMode, on the generated scene) checks: node count, names, positions and collider bounds equal the Phase 0 snapshot; `BuilderContext.SelectSlots` order is unchanged; enemy prefab root collider, tag and scale are unchanged and no child colliders exist; turret `FirePoint` world offset and the bullet/missile/laser stats are unchanged.
- [ ] EditMode and PlayMode pass in batch `-nographics`, including `BuilderAutoPlayTests` (regression gate) and `FullGameTests`. Report counts against the Phase 0 baseline.
- [ ] Headless cost: `AiPlayTests` TIMING mean wall is within +10% of the Phase 0 value. `dotnet test ci/Core.Tests` passes.
- [ ] **WebGL budget:** transferred size (Gzip) ≤ 15 MB in total, stretch goal 10 MB; first visible frame ≤ 8 s after "Play" on a 50 Mbps link with a cold cache; WASM heap ≤ 256 MB. `WebGLBuilder` prints the size per file to `docs/media/build-size.md`.
- [ ] **Frame rate**, measured by `PerfProbe` (`?perf=1`) over 60 s of wave 8 with the AI on, at 1920x1080 in Chrome: on the reference laptop (integrated GPU, see Q4) mean ≥ 60 fps and 1% low ≥ 40 fps; on a low tier (Quality "Low", 1280x720) mean ≥ 30 fps. Scene budget: ≤ 150 draw calls (Frame Debugger in the editor), ≤ 150k triangles visible, textures ≤ 1024 px (palette atlases), total audio ≤ 2 MB (Vorbis, mono SFX).
- [ ] The browser check by the main session and the user sign-off are recorded in the plan's checklist for Phases 2, 4 and 6.
- [ ] No public text states an AI result that `docs/evaluation/` does not support (see Phase 0).

## Risks
- **Silent gameplay drift** from art swaps (collider size, FirePoint, a VFX that adds a collider, an event raised before state changes). Mitigation: the fingerprint and invariant tests run on every phase, and gameplay files may only receive additive event lines (reviewed).
- URP or Linear changes `-nographics` behaviour or shader inclusion. Mitigation: Phase 1 runs the full test suite before any art work.
- The WebGL size budget is blown by URP variants, Animator, TMP atlases or audio. Mitigation: size report every build, variant stripping, ASCII-only font atlas, one quality level for WebGL.
- Licence errors, or a pack that is not actually CC0 (some Quaternius items have changed licence in the past). Mitigation: verify the licence file inside each archive at download time and record its hash; Kenney is CC0 throughout.
- Repo growth from FBX, audio and video. Mitigation: curated subset, a 25 MB cap, the trailer hosted outside git (Q6).
- Stale claims on the website. Mitigation: the Phase 0 gate and Phase 7 review.
- The GameCI or Unity licence for 6000.6.8f1 is not available (see the harder-game plan). Mitigation: a local `-executeMethod WebGLBuilder.Build` and a manual upload are acceptable for the first release.
- Speed control at 2x interacts with Pause/GameOver resets of `Time.timeScale`. Mitigation: a single owner (`SpeedControl`) and PlayMode tests for pause and resume at 2x.

## Reviews
- `platform-engineer`: after Phase 1 (URP/package/settings) and Phase 6 (WebGL template, compression, Pages workflow, size).
- `ml-systems-reviewer`: after Phase 3, to confirm the fingerprint and invariant tests really pin the policy's inputs and that the event additions are behaviour-neutral. Tests and UI code are reviewed by the reviewer of the code under test (`code-reviewer`).

## Implementation Order
Every phase must end with the fingerprint, invariant and full test suite green. Skills for the developer: `testing` (Unity tests are C#; apply the rules' intent: golden recording is an explicit `[Explicit, Category("Record")]` test, not an env var). For Phase 6, also `~/.claude/rules/docker.md` (CI).

0. **Preflight and baseline (no visuals).** Run EditMode, PlayMode and `dotnet test`, and record the counts (the state file says they were not re-run after the layout-hash change). Record `sim_fingerprint.json`, the Phase 0 invariant snapshot and the TIMING baseline. Decide the AI claims allowed in public, either: (a) finish the seeds 1-30 evaluation per the harder-game plan phase 3 and update the README and `docs/evaluation.md`; or (b) the website text says only "a learned builder AI you can watch play" with no numbers, and README/evaluation are marked as describing the earlier game version. Acceptance: tests green or failures listed; golden committed; choice (a)/(b) recorded.
1. **Pipeline switch.** URP and Linear, materials moved to URP shaders in SceneBuilder, one Volume with neutral grading, WebGL Built-in vs URP size measured on the current scene (decision gate above). Acceptance: global test criteria, size delta reported, screenshot shows parity with today.
2. **One-scene art mock (first showable result).** Only the map: Kenney tiles for path, corners and nodes; decor ring outside the play area; palette, sky/ambient, shadows, bloom/tonemap. The three turrets and five enemies get model swaps with no animation yet, and the ArtCatalog fallback is in place. Assets are curated after the pack list is approved. Acceptance: invariant and fingerprint tests green; 4 seeded screenshots in `docs/media/mock/`; **user sign-off on the look before Phase 3**; asset register complete.
3. **Gameplay feedback VFX and animation.** `GameEvents`, the `Presentation` flag, muzzle flashes, missile trail, laser beam glow, impact, death puff with a coin pop, leak flash at the exit, turret build scale-in (child visual only), enemy walk animation and facing, a restyled health bar (same `Image` API). Acceptance: global test criteria, TIMING within +10%, `PresentationTests` with the flag forced on.
4. **UI/UX.** The UI is built by `UiBuilder`, with one design system (font, 9-slice panels, icons, colour roles, 8 px spacing grid). It contains: a top HUD (lives, money, wave X/8 with a countdown bar and a next-wave enemy preview); turret cards (icon, cost, a one-line role, unaffordable state, selected state, hotkeys 1/2/3, Esc or right-click to cancel); a ghost preview plus range ring on hover; a read-only info panel for an existing turret; toasts ("Not enough money", a tip for armoured waves); pause, game over and win as styled cards with stats and Retry/Menu; a 1x/2x speed control; an AI badge with a short "About the AI" panel (text from Phase 0). Accessibility: shapes as well as colour, mute, reduced motion, UI scale. Canvas reference 1920x1080 with match 0.5. Acceptance: `BuilderAutoPlayTests` toggle-wiring test unchanged; tests for speed and pause; browser screenshots at 1280x720, 1920x1080 and 21:9; user sign-off.
5. **Title scene, audio, camera.** Title with Play, Watch AI, How to play and Credits (the credits list every pack); the audio manager and SFX set; an optional music loop; the camera frames the whole map at load, with smooth zoom, edge clamps and middle-drag pan. Acceptance: tests by name still load `Main`; audio is silent in batch; credits match `docs/third-party-assets.md`.
6. **WebGL build and template.** `WebGLBuilder` (from the harder-game plan), the Showcase template, Gzip with fallback, a size report, the `PerfProbe` measurement, and `pages.yml` if the secrets exist (otherwise a local build). Acceptance: the WebGL budget and frame-rate criteria; a browser check (load, build, the AI plays and clears a wave, pause, fullscreen, embedded in a test iframe page); `docs/website-embed.md` with the iframe snippet and recommended sizes.
7. **Media and public docs.** `MediaCapture` takes the seeded screenshot set; a 30-45 s trailer (MP4 H.264 ≤ 10 MB plus WebM) and a README GIF ≤ 5 MB; the README and case study get the new images and the live link; a claims check against Phase 0. Acceptance: media present, links work, `code-reviewer` checks the claims.

## Multiplayer (not designed)
Only the cheap choices that keep it possible: the presentation and simulation split (Design 3), events instead of direct calls, the sim's own seeded `System.Random`, and no gameplay logic in UI code. No networking package, no architecture work.

## Open Questions
1. Website technology and host: can it serve a static folder with custom headers (Brotli), or is GitHub Pages plus an iframe the route? What is the target embed size?
2. Approve the asset pack list (Kenney Tower Defense Kit, UI Pack, Fonts, audio packs; one Quaternius character pack) and the download step.
3. Public AI claims: Phase 0 option (a) finish the evaluation first, or (b) no numbers on the website for now?
4. Reference hardware for the frame-rate target (which laptop/GPU), and is mobile fallback-only acceptable?
5. Is the 1x/2x speed control wanted? It is UX only, but it changes `Time.timeScale` handling.
6. Where to host the trailer: in the repo (≤ 10 MB), a GitHub release asset, or the website itself?
7. Music: none, or one CC0 loop (about 1 MB)?
8. Does Unity's Built-in RP deprecation status in 6000.6 change anything? If URP fails the size gate, is Built-in with no post-processing acceptable?

Approval is the only step left: on approval the `developer` agent builds this phase by phase, stopping for user sign-off after Phases 2 and 4.
