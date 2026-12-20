# Visual overhaul: Phase 0 baseline

Plan: [docs/plans/visual-overhaul-webgl.md](../plans/visual-overhaul-webgl.md). Base commit `f6c6e55` (only tests and docs added on top). Measured 2026-12-20, Unity 6000.6.8f1, batch mode with `-nographics`, on one Windows 11 laptop.

## Test counts

| Suite | Total | Passed | Failed | Skipped | Without the Phase 0 tests |
|---|---|---|---|---|---|
| EditMode | 71 | 70 | 0 | 1 (explicit record test) | 68 passed |
| PlayMode | 17 | 11 | 0 | 6 (5 env-gated drivers, 1 record test) | 10 passed, 5 skipped |
| `dotnet test ci/Core.Tests` | 13 | 13 | 0 | 0 | 13 passed |

`dotnet test` was run with `DOTNET_ROLL_FORWARD=Major`: the project targets .NET 8 and only the .NET 10 runtime is installed.

## Behaviour

- `BuilderAutoPlayTests` (shipped policy, default HP): passed, 9 lives left, 21 turrets, 214.6 sim s.
- `FullGameTests.Laser_Heuristic_Can_Win_The_Default_Game`: passed with the minimum margin, 1 win in seeds 1-6 (seed 6, 4 lives).

These are single test runs, not an evaluation of the policy.

## Headless cost (`AiPlayTests.Measure_Episode_Cost`)

5 Heuristic episodes per run, mean sim 116.7 s.

| How run | Mean wall per episode |
|---|---|
| Inside the full PlayMode suite (**baseline**) | 1.47 s |
| Alone, three repeats | 1.24 s, 1.22 s, 1.16 s |

The +10% limit is 1.62 s inside the full suite. Compare like with like: the two ways of running differ by more than 10%, and the full-suite value is a single run.

## Phase 1: WebGL size, Built-in against URP

Measured 2026-12-20, Unity 6000.6.8f1, URP 17.6.0, one build each of the same one-scene game with `WebGLBuilder.Build` (Gzip with decompression fallback, data caching off). Total of all output files.

| Build | wasm | data | Total bytes |
|---|---|---|---|
| Built-in, Gamma | 7,696,507 | 2,532,976 | 10,366,005 |
| URP, Linear | 9,161,833 | 3,672,873 | 12,971,391 |
| Delta | +1,465,326 | +1,139,897 | **+2,605,386** (2.6 MB) |

The delta is under the 4 MB gate and the total is under the 15 MB budget, but above the 10 MB stretch goal. The URP per-file list is in [build-size.md](../media/build-size.md). The builds were not opened in a browser.

Screenshots of the same dressed scene: [Built-in](../media/phase1/before-builtin.png), [URP](../media/phase1/after-urp.png). The capture renders the UI through the camera, so tone mapping dims it; in the game the overlay UI is not tone mapped.

No EditMode, PlayMode or `dotnet test` run was made for Phase 1 (user instruction: tests run after Phases 3, 6 and 7).

## Phases 4-6: test run and headless cost

Measured 2026-12-20 on the same laptop, `-nographics`.

- EditMode 79: 78 passed, 0 failed, 1 explicit record test skipped. PlayMode 32: 26 passed, 0 failed, 6 skipped (as in Phase 0). `dotnet test ci/Core.Tests`: 13 passed.
- Both goldens matched; neither was re-recorded.
- **Headless cost: the +10% limit is not met.** Inside the full suite the mean was 3.88 s per episode, but the laptop was on battery and busy, so that figure is not comparable. `AiPlayTests.Measure_Episode_Cost` run alone, alternating between the Phase 0 commit (`eeee4ab`, in a temporary worktree) and the current code, on AC power:

| Build | Runs (mean wall per episode, s) | Median |
|---|---|---|
| Phase 0 commit | 2.18, 1.48, 1.56, 1.73, 1.58, 1.65, 1.63, 1.64, 1.73 | 1.64 |
| Phases 0-6 | 2.04, 2.07, 2.11, 2.17, 2.12, 2.08, 2.30, 2.17, 2.17, 2.23, 2.37 | 2.17 |

About +30%. A profile put part of it in scene loading (0.19 s against 0.05 s per load) and part in a slower frame (0.43 ms against 0.33 ms). Switching off the scenery, the camera's drawing and the hidden models in batch mode gave no measurable gain and was not kept. Sim results are unchanged; only training and evaluation wall time grows.

After these runs, photo mode, mesh and texture compression and the size settings were added, and all three suites were run again with the same counts; the goldens still matched. The timing was not measured again.

## Phase 6: WebGL size and triangles

| Build | Downloaded to play (bytes) |
|---|---|
| First build with the art | 17,490,067 |
| Splash screen off, crunched textures, mesh compression | 15,557,100 |
| IL2CPP optimised for size (current) | **14,329,555** (budget 15,000,000; the 10 MB stretch goal is not met) |

Visible triangles in the capture shots are at most 149,741 (2560x1080, crowded), inside the 150,000 budget with little margin. Draw calls, heap size, load time and frame rate were not measured. The build was served locally and returned HTTP 200, but was not opened in a browser.

## Goldens

| File | Pins | Record test |
|---|---|---|
| `Assets/Tests/PlayMode/Golden/sim_fingerprint.json` | 4 fixed (policy, seed) episodes | `SimulationFingerprintTests.Record_Simulation_Fingerprint` |
| `Assets/Tests/EditMode/Golden/scene_invariants.json` | Nodes, slot order, path, colliders, enemy and turret stats | `ArtInvariantTests.Record_Scene_Invariants` |

Both were recorded on this base and their compare tests passed in separate editor runs. They pin current behaviour, not correctness. Record again only for an intended gameplay or policy change, with `-testFilter <record test>`, and review the diff.
