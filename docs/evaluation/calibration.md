# Difficulty calibration (enemy-HP multiplier with +-5% per-seed jitter, as in the evaluation)

Seeds 1..30 per cell, Unity 6000.6.8f1, wall 565.983 s.

| HP x | Policy | Episodes | Wins | Win rate | Mean lives | Mean R |
|---|---|---|---|---|---|---|
| 1 | Random | 30 | 4 | 0.133 | 0.7 | 44.333 |
| 1 | Heuristic | 30 | 0 | 0 | 0 | 30 |
| 1 | standard | 30 | 0 | 0 | 0 | 30 |
| 1 | std+missile | 30 | 0 | 0 | 0 | 30 |
| 1 | std+laser | 30 | 12 | 0.4 | 1.6 | 92.667 |
| 1.2 | Random | 30 | 0 | 0 | 0 | 20.167 |
| 1.2 | Heuristic | 30 | 0 | 0 | 0 | 30 |
| 1.2 | standard | 30 | 0 | 0 | 0 | 30 |
| 1.2 | std+missile | 30 | 0 | 0 | 0 | 30 |
| 1.2 | std+laser | 30 | 0 | 0 | 0 | 30 |
