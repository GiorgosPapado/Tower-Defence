# Evaluation results

> **These results describe an earlier version of the game.** Turret prices and enemy types have changed since (Armored and Boss enemies were added), and the shipped policy was retrained. They have not been re-evaluated for the current game. The source report `docs/evaluation/builder-eval.md` is no longer in the working tree; it is in git history.

Evaluation on seeds 1-30 (N = 30 per cell), in the headless fixed-step simulation (0.133 s per frame). "HP x" is the multiplier on all enemy health (plus a +-5% per-seed jitter); all turret types allowed. Copied from section 1 of `docs/evaluation/builder-eval.md`:

| HP x | Allowed | Policy | N | Win rate [Wilson 95%] | Lives | Waves cleared | Return | Money spent | Turrets std/missile/laser | Wall s |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | all | Random | 30 | 0.733 [0.556, 0.858] | 6.40 +- 0.79 | 6.47 +- 0.47 | 169.7 +- 18.0 | 2012 | 16.9 / 0.7 / 0.5 | 28 |
| 1 | all | Heuristic | 30 | 1 [0.886, 1] | 9.00 +- 0.00 | 8.00 +- 0.00 | 230.0 +- 0.0 | 2550 | 23.0 / 1.0 / 0.0 | 35 |
| 1 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 34 |
| 1 | all | Trained | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2548 | 12.1 / 3.0 / 2.0 | 35 |
| 1.2 | all | Random | 30 | 0.6 [0.423, 0.754] | 4.47 +- 0.75 | 5.77 +- 0.51 | 133.5 +- 18.7 | 1735 | 14.1 / 0.7 / 0.5 | 27 |
| 1.2 | all | Heuristic | 30 | 1 [0.886, 1] | 3.37 +- 0.18 | 8.00 +- 0.00 | 173.7 +- 1.8 | 2540 | 22.9 / 1.0 / 0.0 | 40 |
| 1.2 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 39 |
| 1.2 | all | Trained | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2507 | 17.0 / 1.9 / 1.1 | 37 |
| 1.3 | all | Random | 30 | 0.533 [0.361, 0.698] | 3.50 +- 0.73 | 5.47 +- 0.51 | 115.7 +- 18.3 | 1600 | 12.7 / 0.7 / 0.5 | 26 |
| 1.3 | all | Heuristic | 30 | 0.6 [0.423, 0.754] | 1.33 +- 0.21 | 6.00 +- 0.45 | 103.3 +- 13.4 | 1763 | 15.1 / 1.0 / 0.0 | 28 |
| 1.3 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 38 |
| 1.3 | all | Trained | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2500 | 17.0 / 2.0 / 1.0 | 38 |
| 1.4 | all | Random | 30 | 0.367 [0.219, 0.545] | 1.63 +- 0.52 | 4.50 +- 0.50 | 75.5 +- 15.8 | 1243 | 9.1 / 0.7 / 0.5 | 21 |
| 1.4 | all | Heuristic | 30 | 0 [0, 0.114] | 0.00 +- 0.00 | 2.27 +- 0.08 | 11.3 +- 0.4 | 503 | 2.5 / 1.0 / 0.0 | 10 |
| 1.4 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 41 |
| 1.4 | all | Trained | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2513 | 17.0 / 1.7 / 1.3 | 40 |
| 1.5 | all | Random | 30 | 0.2 [0.095, 0.373] | 0.90 +- 0.43 | 3.70 +- 0.42 | 47.5 +- 13.1 | 932 | 6.1 / 0.7 / 0.5 | 16 |
| 1.5 | all | Heuristic | 30 | 0 [0, 0.114] | 0.00 +- 0.00 | 2.00 +- 0.00 | 10.0 +- 0.0 | 450 | 2.0 / 1.0 / 0.0 | 9 |
| 1.5 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 43 |
| 1.5 | all | Trained | 30 | 1 [0.886, 1] | 9.33 +- 0.14 | 8.00 +- 0.00 | 233.3 +- 1.4 | 2487 | 16.3 / 1.9 / 1.2 | 40 |
| 1.7 | all | Random | 30 | 0.033 [0.006, 0.167] | 0.33 +- 0.33 | 2.73 +- 0.22 | 20.3 +- 7.6 | 590 | 2.7 / 0.7 / 0.5 | 12 |
| 1.7 | all | Heuristic | 30 | 0 [0, 0.114] | 0.00 +- 0.00 | 2.00 +- 0.00 | 10.0 +- 0.0 | 450 | 2.0 / 1.0 / 0.0 | 9 |
| 1.7 | all | HeuristicTuned(standard) | 30 | 1 [0.886, 1] | 10.00 +- 0.00 | 8.00 +- 0.00 | 240.0 +- 0.0 | 2400 | 24.0 / 0.0 / 0.0 | 43 |
| 1.7 | all | Trained | 30 | 1 [0.886, 1] | 1.60 +- 0.19 | 8.00 +- 0.00 | 156.0 +- 1.9 | 2432 | 15.9 / 1.7 / 1.4 | 45 |
