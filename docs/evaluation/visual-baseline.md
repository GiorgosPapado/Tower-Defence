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

## Goldens

| File | Pins | Record test |
|---|---|---|
| `Assets/Tests/PlayMode/Golden/sim_fingerprint.json` | 4 fixed (policy, seed) episodes | `SimulationFingerprintTests.Record_Simulation_Fingerprint` |
| `Assets/Tests/EditMode/Golden/scene_invariants.json` | Nodes, slot order, path, colliders, enemy and turret stats | `ArtInvariantTests.Record_Scene_Invariants` |

Both were recorded on this base and their compare tests passed in separate editor runs. They pin current behaviour, not correctness. Record again only for an intended gameplay or policy change, with `-testFilter <record test>`, and review the diff.
