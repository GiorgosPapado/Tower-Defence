# Plan: Unity CI, harder game, WebGL build

Form: full. The game change alters observations, tests and the shipped policy, and CI/WebGL depend on external services.

## Objective
1. Run the EditMode and PlayMode tests in GitHub Actions with GameCI, so the main safety net is automated.
2. Make the game hard enough that cheap Standard-turret spam loses and the evaluation is no longer pinned at the 240 ceiling. Then retrain on 5 seeds and re-evaluate, so "learned vs hand-written baseline" can be shown with evidence.
3. Publish a playable WebGL build on GitHub Pages with the AI toggle (`B` / button) working.

## Reuse Audit
- Local Unity 6000.6.8f1 is installed at `C:\Program Files\Unity\Hub\Editor\6000.6.8f1` and includes WebGL support. Local batch runs are possible.
- `SceneBuilder.Build` (Assets/Editor/SceneBuilder.cs) already generates scene, enemies (`MakeEnemy`), waves (`Wave`/`G`, lines 76-85), turrets and prices (lines 62-68, 145-147). All balance lives here.
- `Difficulty.HealthMultiplier` already scales enemy HP for the balance tester. `Enemies.TakeDamage` and its slow logic are the place for armor.
- Env-gated drivers (Calibration, Training, Evaluation, RealTimeCheck, EvalSpotCheck) already exist; `TD_SEED` selects the training seed.
- Runtime policy loads via `Resources.Load`, which works on WebGL. Training code is editor/test only.
- To create: `.github/workflows/unity-tests.yml`, `.github/workflows/pages.yml`, `Assets/Editor/WebGLBuilder.cs`, armor support, new enemy types, policy layout hash, multi-seed aggregate report.

## File Structure
```
.github/workflows/unity-tests.yml     NEW  GameCI test runner
.github/workflows/pages.yml           NEW  GameCI WebGL build + Pages deploy
Assets/Editor/WebGLBuilder.cs         NEW  BuildPipeline entry point
Assets/Editor/SceneBuilder.cs         MOD  new enemies, waves, prices, turret stats
Assets/Scripts/Enemies.cs             MOD  armor field, per-hit reduction
Assets/Scripts/Bullet.cs, Turret.cs   MOD  pass hit damage through armor (laser per tick)
Assets/Scripts/AI/PolicyIO.cs, BuilderSpec.cs  MOD  layout hash, optional armor observation
Assets/Resources/builder_policy.json  MOD  retrained
Assets/Tests/**                       MOD  update expectations, add armor tests
docs/evaluation/**, README.md, docs/case-study.md   MOD  new results
```

## Design
**Harder game.** Add two enemy types and rebalance:
- Armored: flat damage reduction per hit (minimum 1). Standard bullet 25 damage vs armor 20 does 5. Missile 45 does 25. Laser damage-over-time is per tick and is reduced the same way, with a lower armor value so it stays useful.
- Boss (wave 8): high HP, medium armor, slow.
- Re-price so each turret has a role: Standard cheap against swarms (Fast/Grunt), Missile for armored and clustered, Laser for slow plus sustained. Do not expect Standard-only to win.
- Keep the 8 waves and 10 lives. Keep `Difficulty.HealthMultiplier` as the hook.
- Observation: add an armor-weighted enemy term only if the trained policy cannot cope without it. Any change to observation size or slot layout changes the parameter count, so store a `layoutHash` in the policy JSON and reject mismatches (fixes the known README limitation).

**Target for "hard enough" (the metric).** Decision supported: does a learned builder beat hand-written rules. Baselines: Random, Heuristic (all variants), HeuristicTuned. Calibrate at HP x1.0 so that HeuristicTuned (Standard only) wins at most 30% of 30 seeds and the best of the other heuristic variants wins between 20% and 80%. Validation: train on seeds 1000-1999 (5 training seeds x 30 generations), evaluate on seeds 1-30, disjoint as today. Select the checkpoint on held-out seeds that are neither train nor eval (new range 2000-2009), not on eval. Report mean and spread across the 5 training runs and Wilson intervals.

**CI.** GameCI `unity-test-runner@v4` with EditMode and PlayMode matrix; library cached; env-gated drivers stay skipped. Secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (or `UNITY_SERIAL` if the license route requires it).

**WebGL.** `WebGLBuilder.Build` runs SceneBuilder, sets the scene list, compression `Disabled` (GitHub Pages does not send Brotli/Gzip headers), output `build/WebGL`. The workflow uses `game-ci/unity-builder@v4` with `targetPlatform: WebGL` and `buildMethod: WebGLBuilder.Build`, then `actions/upload-pages-artifact` and `actions/deploy-pages`. Note `Input.GetKey` and the UI button are used for the AI toggle, so no code change is expected; cursor and `Time.timeScale` pause must be checked in-browser.

## Acceptance Criteria
- [ ] `unity-tests.yml` passes on a push: EditMode and PlayMode jobs green, with test counts printed (proof: Actions run URL). 
- [ ] In a local batch run, SceneBuilder prints `BUILD OK` and the scene contains the new enemy prefabs (`EditMode` test asserts the 5 prefabs and 8 waves exist).
- [ ] Armor unit tests: Standard hit on armor 20 deals 5; minimum damage is 1; laser tick is reduced (EditMode, `Enemies` tests).
- [ ] Calibration report (`docs/evaluation/calibration.md`) shows HeuristicTuned wins <= 9/30 at HP x1.0 and at least one other policy between 6/30 and 24/30. Command: `TD_CALIBRATE=1` run.
- [ ] 5 training runs (`TD_SEED=1..5`) complete; `builder-training.csv` per seed saved; aggregate table with mean, spread and Wilson intervals in `docs/evaluation/builder-eval.md`.
- [ ] Evaluation on seeds 1-30 shows return not at the maximum for the best baseline, and the report states plainly whether Trained beats HeuristicTuned (no wording change if it does not).
- [ ] Policy JSON includes `layoutHash`; a test loads a policy with a wrong hash and expects fallback with a warning.
- [ ] Local EditMode and PlayMode runs pass with the regression gate (`BuilderAutoPlayTests`) updated to the new shipped policy and expected outcome.
- [ ] `pages.yml` deploys; the Pages URL loads, the scene renders, a turret can be placed, `B` starts AI play and a wave is cleared (manual check, plus a screenshot saved to `docs/`).
- [ ] README: live-demo link, CI badges, updated results, honest limitations. `dotnet test ci/Core.Tests` still passes.

## Risks
- GameCI image for Unity 6000.6.8f1 may not exist yet; license activation for Unity 6 personal accounts changed. Mitigation: check game-ci image tags first; fall back to the nearest supported 6000.x version only with the user's approval, or use serial-based activation.
- Rebalancing may make the game unwinnable or leave baselines still at the ceiling. Mitigation: calibrate with the HP grid first (cheap), tune in small steps, keep a human-playable check on wave 8.
- The training runs are long (5 seeds x 30 generations of full headless games). Mitigation: run in background with `TD_RESUME`, one process at a time (Unity locks the project).
- Retraining invalidates the README results and the regression-gate test; both must be updated in the same phase or CI fails.
- WebGL: build size, memory, TMP font stripping, `Resources` stripping of the JSON policy. Mitigation: confirm policy loads in browser (label shows trained policy, not fallback).
- Committing license data: never. Secrets only in GitHub settings.

## Reviews
- `ml-systems-reviewer` after phase 3 (leakage, seed splits, selection, reproducibility).
- `platform-engineer` after phases 1 and 4 (workflows, caching, Pages, build settings).

## Implementation Order
0. Preflight (no code): confirm `Assets/Scenes/Main.unity` and `Assets/Generated` are tracked or can be regenerated in CI; confirm Unity runs a batch EditMode test locally; check game-ci image tags; commit the current cleanup first so this work starts from a clean tree.
1. Unity CI. Files: `unity-tests.yml`. Criteria: green run. Needs the user to add the repo secrets.
2. Harder game. Files: Enemies, Bullet, Turret, SceneBuilder, tests. Criteria: armor tests, BUILD OK, calibration targets. Re-run calibration until met.
3. Retrain and re-evaluate. Files: policy JSON, layout hash, docs/evaluation, README, case study, regression test. Criteria: 5 seeds, honest report, local tests green.
4. WebGL. Files: `WebGLBuilder.cs`, `pages.yml`. Criteria: local `-executeMethod WebGLBuilder.Build` succeeds, then a deployed page passes the manual check.
5. Docs and final review. Update README, case study, tag `pre-rewrite`, run both reviewers.

## Open Questions
1. Do you have, or will you create, a Unity license and the secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` in the GitHub repo settings? Phases 1 and 4 cannot go green without them.
2. Is the repository public and may GitHub Pages be enabled (Settings > Pages > GitHub Actions)?
3. Armor-based difficulty (my assumption) versus other mechanics such as flying enemies or regeneration. Armor is the smallest change that breaks Standard spam.
4. Retraining will replace the shipped policy and the published results. Confirm that is acceptable.
5. Training time: 5 seeds will occupy the machine for hours. Is running it locally in the background OK?
6. May the plan commit the existing cleanup as the first commit, and create the `pre-rewrite` tag?
