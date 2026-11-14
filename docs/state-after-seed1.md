# Project state after training seed 1

Date: 2026-11-09. Work was stopped by request after training seed 1. The evaluation on seeds 1-30 was started and killed before it finished, so **there are no results for the new game yet**.

Committed baseline: `a727b2c` (legacy removed, core CI project, case study, plan). Everything below is **uncommitted** in the working tree.

## What changed

**Harder game (Phase 2).**
- Enemies have a flat `armor`. Discrete hits do `max(1, damage - armor)`. Laser ticks lose `armor * 0.5` dps per second, minimum 1.
- New enemies: Armored (HP 220, armor 20, speed 5.5) and Boss (HP 2200, armor 28, speed 3, wave 8 only). Waves 4-8 reworked.
- Rebalance: Missile 250 to 200, Laser 300 to 250, Standard bullet damage 25 to 24, Laser dps 45 to 52. Standard stays at 100.
- 7 new EditMode armor tests (`Assets/Tests/EditMode/ArmorTests.cs`).
- Calibration driver now runs 30 seeds with the evaluation's jitter, and takes `TD_CAL_MULTS` and `TD_CAL_POLICIES`.

**Policy file (Phase 3, partial).** `PolicyIO` and `BuilderSpec` were changed for a layout hash, with a test change in `BuilderControllerTests`. I have not reviewed this diff and it has not been run since the change.

## Calibration (HP x1.0, seeds 1-30)

| Policy | Wins | Mean return |
|---|---|---|
| Random | 4/30 | 44.3 |
| Heuristic (cycle) | 0/30 | 30 |
| standard (HeuristicTuned) | 0/30 | 30 |
| std+missile | 0/30 | 30 |
| std+laser | 12/30 | 92.7 |

At HP x1.2 nothing wins (Random 0, std+laser 0). Standard-only spam no longer wins, which was the goal. The game is very sensitive to the balance values: heuristics jumped between 0 and 30 wins on small changes.

## Training, seed 1

Band x0.9-1.1, 30 generations, population from the driver defaults, 3270 s wall time. Checkpoint chosen on held-out seeds 2000-2009 (disjoint from training 1000-1999 and evaluation 1-30).

| Quantity | Value |
|---|---|
| Best generation (held-out) | 18 |
| Trained, held-out return | 240 (ceiling) |
| Heuristic, held-out return | 30 |
| Random, held-out return | 62.5 |

The held-out return sits at 240 from about generation 22 onward (`docs/evaluation/builder-training-seed1.csv`). The shipped policy is `Assets/Resources/builder_policy.json`; a copy is in `docs/evaluation/policies/builder_policy_seed1.json`.

How to read this: the held-out score is selection-maximised (the checkpoint was picked on it), the held-out seeds are only 10, and nothing here says the policy beats a good hand-written baseline. The calibration baselines are far below 240, so the learned policy is clearly better than Standard-only rules. The std+laser heuristic wins 12/30 on seeds 1-30, while the trained policy scores at the ceiling on 10 held-out seeds. Those two numbers are on different seed sets and are not a comparison.

## What is not done or not verified

- **Evaluation on seeds 1-30 did not finish.** The old `builder-eval.md/json` were removed by the driver and the new ones do not exist. There is no trained-vs-baseline table for the harder game.
- **Only one training seed.** The plan's 5 seeds, mean and spread were dropped on request. Any claim about the learned policy rests on one run.
- **Tests not re-run after the Phase 3 code changes.** Last confirmed in Phase 2: EditMode 65/65, PlayMode 10 passed, 5 skipped. The regression gate `BuilderAutoPlayTests` passed then with 1 life left, against the old policy. It has not been run against the new policy.
- **README, case study and `docs/evaluation.md` are stale.** They still describe prices 100/250/300, the old results and the old training band.
- **Layout-hash diff unreviewed.** The ML reviewer has not been run.

## Housekeeping

- A stray `Assets/InitTestScene*.unity` file appears after batch test runs. It was deleted; do not commit it.
- Old training outputs (`builder-training.csv`, `builder-training-summary.json`) and old eval reports are deleted in the working tree. They remain in git history.
- The stopped agent had left a script, `eval.sh`, that relaunched Unity after each kill. It and all Unity processes were ended. The script is in the session scratchpad, not the repo.

## Still planned, not started

- Unity test CI and GitHub Pages deploy (deferred: needs repo secrets and Pages).
- WebGL build script and local build.
- Re-run evaluation on seeds 1-30, update the regression gate, run the tests.
- Update the README and case study with the real numbers and the one-seed limitation. No `pre-rewrite` tag, by request.

## Suggested next step

Run the evaluation alone (`TD_EVAL=1`, PlayMode category `Evaluation`, one Unity process) with std+laser included as a baseline, then run EditMode and PlayMode tests. Review the layout-hash change before committing.
