# Amazefront

Amazefront is a 3D tower defence game made in Unity. Place turrets on build nodes, earn money for kills, and stop eight waves of enemies before they drain your 10 lives. The project also contains a small learned "builder" AI that can play the game for you and doubles as a balance-testing tool.

[![CI](https://github.com/GiorgosPapado/Tower-Defence/actions/workflows/ci.yml/badge.svg)](https://github.com/GiorgosPapado/Tower-Defence/actions/workflows/ci.yml)

![Gameplay: turrets firing on enemies along the path](docs/media/gameplay.gif)

| | |
|---|---|
| ![Title screen](docs/media/gallery/current/title.jpg) | ![A staged battle scene](docs/media/gallery/current/02-battle.jpg) |
| ![Turrets up close](docs/media/gallery/current/03-turrets.jpg) | ![The boss near the exit](docs/media/gallery/current/04-boss.jpg) |

The stills are staged captures; the GIF is from a real AI-played game. How the look changed, from the first version to now: [docs/media/gallery](docs/media/gallery/README.md).

## Features

- 8 hand-built waves of five enemy types (Grunt, Fast, Tank, Armored, and a Boss in the last wave). Win by clearing all of them, lose when lives reach 0.
- Three turret types: Standard, Missile (area damage), Laser (continuous damage and slow). Costs 100 / 200 / 250, start money 500.
- Build nodes along a winding path with a range preview and a turret info panel; HUD with lives, money, wave countdown and next-wave preview; 1x/2x speed, pause, win and game over screens.
- Title screen, synthesised sound effects and music loop, camera pan and zoom, a photo mode that hides the HUD.
- The scene, prefabs, materials and waves are generated from code; CC0 models dress it ([register](docs/third-party-assets.md)).
- AI auto-play (title screen, HUD button or `B`) and a headless, fast-forward evaluation harness.
- A browser (WebGL) build with a click-to-play page that can be embedded in an iframe. It is built locally; it is not deployed anywhere yet.

## Run from source

1. Install Unity **6000.6.8f1** (see `ProjectSettings/ProjectVersion.txt`).
2. Clone the repo and open the repo folder in Unity Hub.
3. Open `Assets/Scenes/Title.unity` (or `Main.unity` to skip the title screen) and press Play.

Controls:

| Input | Action |
|---|---|
| `1` `2` `3` or the turret cards | Select a turret; click a build node to place it |
| `Esc` or right click | Cancel the selection, close the info panel |
| Click a turret | Show its info |
| `P` | Pause / resume |
| `F` | 1x / 2x speed |
| `B` | Toggle AI auto-play |
| `M` | Mute |
| `H` | Photo mode (hide the HUD and health bars) |
| `W` `A` `S` `D` (or arrows), middle drag | Move the camera |
| Mouse wheel | Zoom the camera |

## Web build

With the editor closed (Unity 6000.6.8f1 with the Web module):

```
Unity.exe -batchmode -nographics -quit -projectPath <repo> -buildTarget WebGL -executeMethod WebGLBuilder.Build -logFile webgl.log
python -m http.server 8000 --directory build/WebGL
```

Then open <http://localhost:8000/>. Hosting and iframe embedding are described in [docs/website-embed.md](docs/website-embed.md). Phones and browsers without WebGL 2 get screenshots instead of the game. Frame rate and load time have not been measured.

## How the scene and assets are generated

`Assets/Editor/SceneBuilder.cs` creates everything under `Assets/Generated` and the scene `Assets/Scenes/Main.unity`. Use the menu **TowerDefence > Build Scene**, or from the command line:

```
Unity -batchmode -nographics -projectPath <repo> -executeMethod SceneBuilder.Build -quit
```

The log contains a line starting with `BUILD OK` on success.

## AI builder agent

A small learned "builder" can play the game for you and was meant as a balance-testing tool.

The shipped policy was retrained on the current game (seed 1, one run). Its evaluation against the baselines on seeds 1-30 has not been completed, so there are no results for the current game yet.

> **The results further down describe an earlier version of the game and an earlier policy.** Turret prices and enemy types have changed since (Armored and Boss enemies were added).

On the tested setup (30 seeds per cell, headless fixed-step simulation), the trained builder policy ties a tuned heuristic that only builds the cheap Standard turret: both win 30/30 at every enemy-health scale from x1.0 to x1.7. The trained policy is worse than that heuristic on lives at x1.5 and x1.7. The tie says more about the game than the agent: it is effectively solved by spamming the cheap turret, so the evaluation cannot show the learned agent being better. Details: [docs/evaluation.md](docs/evaluation.md) and [docs/case-study.md](docs/case-study.md).

The AI decides which turret type (none / Standard / Missile / Laser) to place on which of the 24 build slots closest to the path, once per second of game time.

- **Policy:** a small MLP (observation -> 24 tanh units -> 73 action logits, 2,713 parameters) with invalid actions masked out. Weights are in `Assets/Resources/builder_policy.json` together with training metadata.
- **Training:** OpenAI-style Evolution Strategies (antithetic sampling, centered ranks, seeded), implemented in C# and run inside Unity in batch mode. Return = 100 * win + 10 * lives left + 5 * waves cleared. The shipped policy is generation 18 of 30, chosen on held-out seeds 2000-2009 (details in `docs/state-after-seed1.md`).
- **Why not ML-Agents:** `pip` on the development machine (Python 3.12) only offered `mlagents <= 0.28`, which does not support Unity 6, and torch / numpy / gymnasium were not installed. The observation / action interface (`BuilderSpec`) is kept stable so another trainer could plug in later.
- **In the game:** `BuilderController` loads the policy from Resources (falls back to a heuristic policy with a warning if it is missing or invalid) and uses the same observe / mask / apply code path as the evaluation episodes. After each AI build the shop selection is cleared.
- **Balance tester:** `EpisodeRunner` plays a full game headless at a fixed time step (`SimClock`) with a configurable enemy-health scale and an allowed-turret-type filter.

### Reproduce

These are env-gated PlayMode tests (skipped in the normal test run). Run one at a time, since a project can only be open in one Unity process. Example (PowerShell):

```
Unity.exe -batchmode -nographics -projectPath <repo> -runTests -testPlatform PlayMode -testCategory Training -testResults training.xml -logFile training.log
```

| Category | Enable with | Output |
|---|---|---|
| `Calibration` | `TD_CALIBRATE=1` (`TD_CAL_SEEDS`, `TD_HP_LO`, `TD_HP_HI`) | `docs/evaluation/calibration.md` |
| `Training` | `TD_TRAIN=1` (`TD_SEED`, `TD_GENERATIONS`, `TD_POP`, `TD_SIGMA`, `TD_LR`, `TD_BUDGET`, `TD_RESUME`) | `Assets/Resources/builder_policy.json`, `docs/evaluation/builder-training-seed<N>.csv` |
| `Evaluation` | `TD_EVAL=1` (`TD_BUDGET`, `TD_RESUME`) | `docs/evaluation/builder-eval.md` and `.json` |
| `RealTimeCheck` | `TD_RT=1` (`TD_BUDGET`, `TD_RESUME`) | `docs/evaluation/realtime-check.md` and `.json` |
| `EvalSpotCheck` | `TD_SPOT=1` | `docs/evaluation/spot-check.md` |

Seeds: training episodes use seeds 1000-1999, evaluation uses seeds 1-30 (disjoint, asserted in the driver). The shipped policy was trained with seed 1, 30 generations, population 24, enemy HP band x0.9-1.1. See `docs/state-after-seed1.md` for the training record.

### Results

Evaluation on seeds 1-30 (N = 30 per cell), in the headless fixed-step simulation (0.133 s per frame). "HP x" is the multiplier on all enemy health (plus a +-5% per-seed jitter); all turret types allowed. These are for the earlier policy and game:

The full results table (24 rows, HP x1.0 to x1.7) is in [docs/evaluation.md](docs/evaluation.md).

What this showed for the earlier version (details and caveats in [docs/evaluation.md](docs/evaluation.md)):

- Trained beats Random at every HP scale and beats the plain Heuristic from x1.3 upward (the plain heuristic wastes money on Missile / Laser turrets). It also has a higher return than the plain Heuristic at x1.0 and x1.2.
- **Trained only ties the tuned heuristic** (HeuristicTuned, standard turrets only) on win rate at every scale (both 30/30) and is **worse on return at x1.5 and x1.7**. The learned policy does not beat a competent hand-written baseline, and that baseline sits at the score ceiling, so the matrix cannot show Trained being better. The x1.5/x1.7 degradation may reflect the checkpoint choice (generation 6 of 30).
- **Balance finding (headless fixed-step simulation, 0.133 s per frame):** Standard turrets alone win 30/30 at x1.3 and x1.4 for every policy (even Random); Missile-only and Laser-only lose 30/30 at both scales for every policy (wave 3 reached, 2 waves cleared). With current prices and enemy health the game is effectively solved by spamming the cheap Standard turret in this simulation. The experiment cannot separate "too expensive" from "too weak".
- At the default scale x1.0, in the same simulation, the then-shipped policy won 30/30 with full lives.
- **Validity checks:** a finer-step re-run (0.0167 s per frame; Trained and HeuristicTuned at x1.0 and x1.4, seeds 1-10) gives 10/10 wins with 10 lives and return 240.0 in all four cells, the same as the coarse step, so those conclusions do not change (`docs/evaluation/realtime-check.md`; N = 10, ceiling-bound). A re-run of 10 recorded evaluation episodes (Trained x1.4, HeuristicTuned x1.3, seeds 1-5) reproduced them exactly, 10 of 10 (`docs/evaluation/spot-check.md`; all at the 240 ceiling).

### Limitations of the earlier evaluation

- One scene and map, one deterministic game; episodes differ only by a +-5% enemy-HP jitter from the seed (and the Random policy's RNG). The jitter is a deterministic per-seed sawtooth, and Trained / Heuristic / HeuristicTuned are deterministic, so the Wilson intervals describe the jitter population rather than sampling variance. Seeds are paired across policies, while the verdicts treat cells as independent (a conservative statement only).
- One training run (seed 1) and no second training seed, narrow training band (x1.3-1.4), no variance across training runs. The evaluated checkpoint was chosen on 6 centre seeds in the training range; the stored `trainReturn` is selection-maximised (optimistic). The training code of `planCommit` 0aa7c6f was the working tree, not an exact commit.
- Ceiling effect: the best baseline hits the maximum return at all tested scales.
- The turret-type ablation is out-of-distribution for the Trained policy and mixes cost and power effects.
- Observation clamping: the per-type turret counts (/20) saturate at 24 turrets and HeuristicPolicy miscounts after 20 are built; the HP observation (/5000) is clamped and the HP multiplier is not observable. The policy file stores no slot-layout hash. Determinism is tested only for the pairs in the tests.
- All numbers are from the fixed-step simulation (0.133 s per frame); only four cells were repeated at a finer step.

## Project layout

```
Assets/Scripts/                game scripts (Runtime assembly)
Assets/Scripts/AI/             builder agent: observation, actions, policies, ES trainer, episode runner, controller
Assets/Editor/SceneBuilder.cs  generates scene, prefabs, materials, waves
Assets/Resources/              trained policy (builder_policy.json)
Assets/Tests/EditMode/         unit tests
Assets/Tests/PlayMode/         full-game, determinism, auto-play tests and env-gated drivers
docs/evaluation/               calibration, training, evaluation and validity-check reports
docs/plans/                    design plan
ci/Core.Tests/                 .NET tests for the Unity-free core (run by GitHub Actions)
```

## Tests

The Calibration / Training / Evaluation / RealTimeCheck / EvalSpotCheck drivers are skipped unless their env var is set. Run from Window > General > Test Runner, or:

```
Unity.exe -batchmode -nographics -projectPath <repo> -runTests -testPlatform EditMode -testResults editmode.xml
Unity.exe -batchmode -nographics -projectPath <repo> -runTests -testPlatform PlayMode -testResults playmode.xml
```

At the last full run (2026-12-20): EditMode 78 pass, 1 skipped; PlayMode 26 pass, 6 skipped; `dotnet test ci/Core.Tests` 13 pass. Two recorded references check that gameplay is unchanged, and headless episodes became slower with the new art ([visual-baseline.md](docs/evaluation/visual-baseline.md)). One PlayMode test auto-plays a full game with the trained policy and asserts a win with lives left (an intentional regression gate for the shipped policy: it breaks on a retrain or rebalance by design).

## CI

`.github/workflows/ci.yml` runs `dotnet test ci/Core.Tests` (the Unity-free core: MLP policy, evolution strategy, statistics) on push and pull request. The Unity tests are not run in CI. The pre-rewrite project files that used to live in `legacy/` were removed; they remain in git history (suggested tag name: `pre-rewrite`, not created).

## Credits and licence

Models by [Kenney](https://kenney.nl) and [Quaternius](https://quaternius.com), all CC0; sound effects and music are synthesised by the project. Asset register: [docs/third-party-assets.md](docs/third-party-assets.md).

All rights reserved, see [LICENSE](LICENSE). The source is public to view only; it may not be used, copied or redistributed without written permission. Third-party assets are under their own licences, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
