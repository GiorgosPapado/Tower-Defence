# Case study: a learned builder for a tower defence game

![The game today (staged capture)](media/gallery/current/02-battle.jpg)

## The game since this study

The game was later given a new look and interface, and a browser build: URP rendering, CC0 low-poly models, effects and synthesised audio, a new HUD and title screen. Screenshots from each step are in the [gallery](media/gallery/README.md); build and hosting notes are in [website-embed.md](website-embed.md), and asset licences in [third-party-assets.md](third-party-assets.md) and [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

For the visual work, two recorded references check that gameplay did not change: the results of four fixed (policy, seed) episodes and the scene's gameplay layout. Headless episodes got slower, which matters for training and evaluation time ([visual-baseline.md](evaluation/visual-baseline.md)).

Controls: `1` `2` `3` select a turret, `P` pause, `F` speed, `B` AI, `M` mute, `H` photo mode, `WASD` / arrows / middle drag move, wheel zooms.

> **Everything below describes an earlier version of the game**, before the Armored and Boss enemies, the price changes and the retrained policy. It has not been re-evaluated.

## Problem

A small Unity tower defence game (8 waves, 10 lives, three turret types costing 100 / 250 / 300, start money 500) needed a balance-testing tool. The goal was a learned "builder" agent that places turrets, and to find out whether it is better than simple hand-written baselines.

## Method

- Agent: a small MLP policy (one hidden layer of 24 units) over a fixed observation/action interface with action masking, so it can never pick an illegal build.
- Training: OpenAI-style evolution strategy (30 generations, population 24, sigma 0.1, learning rate 0.05), on training seeds 1000-1999 with enemy health scaled to x1.3-1.4.
- Evaluation: seeds 1-30 (N = 30 per cell), enemy-health scales x1.0 to x1.7 with a +-5% per-seed jitter, headless fixed-step simulation (0.133 s per frame). Baselines: Random, a plain cycling Heuristic, and a tuned Heuristic (standard turrets only) chosen on training seeds. Win rates carry Wilson 95% intervals.

## Results

Full tables are in [evaluation.md](evaluation.md) and [evaluation.md](evaluation.md).

- Trained vs Random: better at every scale, from 1.00 vs 0.73 win rate at x1.0 to 1.00 vs 0.03 at x1.7.
- Trained vs plain Heuristic: the heuristic collapses between x1.3 (win rate 0.6) and x1.4 (0/30); Trained wins 30/30 throughout.
- Trained vs tuned Heuristic (standard only): both win 30/30 at every scale. Return is equal (240.0, the maximum) at x1.0-1.4; Trained is lower at x1.5 (233.3 vs 240.0) and x1.7 (156.0 vs 240.0, with 1.60 lives left on average).
- Ablation: standard turrets alone win 30/30 at x1.3 and x1.4 for every policy, even Random; missile-only and laser-only win 0/30.

## Lesson

A learned agent has to beat a cheap, competent baseline before the result means anything. Against the plain heuristic the trained policy looked clearly better, but that was because the plain heuristic wastes money on missile and laser turrets. Once a tuned baseline was added, the advantage disappeared. The game itself is effectively solved by spamming the cheap turret, so the benchmark is saturated (ceiling effect) and cannot separate the agent from the baseline.

## Limits

- One scene, one deterministic game; variation comes only from the HP jitter. Zero-variance cells say little.
- One training seed, one trained policy, narrow training band (x1.3-1.4); the shipped checkpoint is generation 6 of 30, which may explain the degradation at x1.5-1.7.
- Calibration seeds (1-10) overlap evaluation seeds (1-30).
- All results are from the fixed-step simulation; only a few cells were re-checked at a finer step (see `docs/evaluation/realtime-check.md`).

## What next

- Rebalance missile and laser (cost or damage) so that cheap-turret spam stops dominating; the ablation cannot separate "too expensive" from "too weak".
- Re-evaluate on a harder scale or a second map, where the tuned baseline no longer saturates.
- Train with more seeds and compare checkpoints and training runs.
