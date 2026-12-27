# Campaign Map2: tuning record (Phase 2c)

Scripted build orders on fixed seeds 1-3 (enemy health jitter 5%), no AI, headless fixed-step clock.
Tests: `Phase2cPlayTests`, `Map2Tests`. Numbers live in `MapDefinition.Map2`. These pin the current tuning, not
"correct" balance.

## Numbers

- Start money 450, 10 lives, 5 s between waves, 10 waves. Enemy types are Map1's.
- Two routes, `south` and `north`, from the left edge, merging at cell (7,4), then one road to the exit.
- 10 pads: 0-2 south arm, 3-5 north arm, 6-7 by the merge ($80 rubble each), 8-9 shared road.
  Each route has at least 6 pads within Standard range (9).
- Waves (S = south, N = north): 4 Grunt S / 6 Swarm N / 5 Grunt S + 2 Runner N / 2 Plated N / 9 Swarm S + 1 Plated N /
  4 Runner N + 5 Grunt S / 1 Tank S + 2 Plated N / 14 Swarm N + 6 Grunt S / 2 Tank N + 3 Plated S + 4 Runner N /
  10 Swarm S + 2 Plated N + Boss S.

## Results

| Build | Seeds | Result |
|---|---|---|
| South arm only: S0 S2 L1, then upgrades of pads 1, 0, 2 | 1, 2, 3 | loses (wave 5) |
| North arm only: S3 S5 L4, then upgrades of pads 4, 3, 5 | 1, 2, 3 | loses (wave 5) |
| Both: S2 S5 L8 G8 M9, clear 6, L6, clear 7, L7, M1, L4, G6 G7 G9 | 1, 2, 3 | wins with 7 lives (2 stars) |

Pad letters: S Standard, M Missile, L Laser, G upgrade; the number is the pad index in the definition.

Stars: 3 = no life lost, 2 = half or more left, 1 = won.

## Effect of the first-wave wait on Map1 (open)

Phase 2c starts the first wave only after the first turret, by switching `WaveSpawner` off until then. Switching it on
again moves its `Update` after the other scripts, which shifts spawn timing by about a frame. On Map1 the Phase 2b
comparison is that close: "upgrades only" now ends with 6 lives instead of 5 and ties "build + upgrade" (6), so
`CampaignBalanceTests.Build_Plus_Upgrade_Beats_...` fails. With the wait removed it passes (5 against 6).
About twenty other mixes tried at the same cap also ended with 6 lives or fewer. Map1 was not retuned.

## Build and upgrade time (gameplay phase 1)

With build and upgrade time the stated winning build above loses at wave 9 on every seed, because the early upgrade
of pad 8 takes its only strong turret offline. No map or turret number was retuned. The stated build changed:

- Old: S2 S5 L8 G8 M9, clear 6, L6, clear 7, L7, M1, L4, G6 G7 G9
- New: S2 S5 L8 L9, clear 6, L6, clear 7, L7, M1, L4, G8 G6 G7 G9

| Build | Seeds 1, 2, 3 |
|---|---|
| New stated build | wins with 7, 6, 6 lives |
| South arm only | loses (wave 5) |
| North arm only | loses (wave 5) |

## Raider and turret health (gameplay phase 2)

Map2 waves 4, 6, 8, 9 and 10 each add one Raider (160 hp, speed 5.5, reward $30; range 7, 2 s charge, 40 damage, at
most every 4 s), entering south, north, south, south, north. Other numbers and the stated orders are unchanged; Map2 has
its own enemy list with the pre-retune health. No repairs in the scripted orders.

| Build | Seeds 1, 2, 3 |
|---|---|
| Stated build (lives left) | wins with 6, 6, 6 (was 7, 6, 6) |
| South arm only | loses (wave 5) |
| North arm only | loses (wave 5) |

## New turrets (gameplay phase 4)

Map2 now also offers the Repair station ($150) and the Railgun ($300). Waves, prices and the stated builds are unchanged,
and the stated builds use neither. The Frost tower ($175) is built and tested but no map lists it before Map3.

Counters (`TurretCounterTests`): one wave of one robot type on Map1's road, dice off, seeds 1-3, the same result on every seed.

| Build, money | Loses to | Stops without a leak |
|---|---|---|
| 6 Standards, $600 | 12 Plated | 24 Swarm |
| 3 Missiles, $600 | 14 Runners | 14 Swarm |
| 3 Lasers, $750 | 50 Swarm, 0.12 s apart | 6 Plated |
| 3 Railguns, $900 | 24 Swarm | 6 Plated; 3 Tanks |

Open for the balance phase: Lasers only lose to a very dense swarm (they stopped 24 Swarm at 0.25 s, seed 1), and 3
Railguns stopped 6 Raiders without a leak (seed 1), so the Raider is not yet a counter to the Railgun.

## Medic, Splitter and Siege walker (gameplay phase 5)

Map2 waves 5, 7 and 9 each add one Medic from the north (140 hp, speed 5.5, reward $40; heals robots within 4 by 8 health
per second, not itself, and several Medics do not stack). The Splitter and the Siege walker are built and tested, but no
wave uses them before Map3 and Map4. The stated orders are unchanged and no number was retuned.

| Build | Seeds 1, 2, 3 |
|---|---|
| Stated build (lives left) | wins with 7, 7, 6 (was 6, 6, 6) |
| South arm only | loses (wave 5) |
| North arm only | loses (wave 5) |

The stated build does slightly better because each Medic also pays $40: these Medics are not yet a real threat to it.

Counters (`TurretCounterTests`, same rules as in phase 4), both builds for the same money, the same result on every seed:

| Robots | Wrong build | Answer, no leak |
|---|---|---|
| 16 Medics, 0.4 s apart, $1200 | 6 Missiles: lose | 4 Railguns |
| 9 Splitters, 0.8 s apart, $1200 | 4 Railguns: lose | 6 Standards with 3 Missiles behind |
| 3 Siege walkers, 2 s apart, $1500 | 6 Lasers: all destroyed, 2 leaks | 5 Railguns |

Open for the balance phase (seed 1 only):

- Three Siege walkers also leaked past every build tried without a Railgun, and destroyed most of its turrets.
- Eleven Standards ($1100) and 6 Lasers ($1500) also stopped 9 Splitters without a leak, so splash is not the only answer.
- 6 Standards and 3 Lasers stopped 5 Medics without a leak: a few Medics alone are weak.

## Balance (gameplay phase 6, second call)

| Value | Old | New | Reaches Map1? |
|---|---|---|---|
| Overdrive speed | +25% | +20% | yes, the dice are shared |
| Medic healing, per second | 8 | 12 | no Medic there |
| Medic reward | $40 | $20 | no Medic there |
| Raider health | 160 | 200 | no Raider there |
| Boss health (Map2) | 1400 | 2600 | no |
| Wave 8, Grunt | 6 | 10 | no |
| Wave 9, Tank; Plated; Runner | 2; 3; 4 | 4; 7; 6 | no |
| Wave 10, Plated | 2 | 8 | no |

The last three waves are clearly heavier, not a light touch: with smaller changes the strategies ended within about a
life of each other. The stated build changed too, because the old one now loses with Overdrive and with Hardened forced
(seen on nearly the same waves, before the last step of tuning):

- Old: S2 S5 L8 L9, clear 6, L6, clear 7, L7, M1, L4, G8 G6 G7 G9
- New: S2 S5 L8 L9, G2 G5, clear 6, L6, G2 G5 G8 G9 G6, clear 7, L7, G7, L4, M1

Lives left, seeds 1, 2, 3 (old numbers and build -> new):

| Build | Result |
|---|---|
| Stated build, dice off | 7, 7, 7 -> 7, 7, 7 |
| Overdrive | 1, 1, 1 -> 4, 4, 4 |
| Hardened | not recorded -> 5, 5, 2 |
| Regeneration | not recorded -> 9, 9, 6 |
| Short circuit | 8 to 10 -> 9, 10, 9 |
| Rust | 8 to 10 -> 9, 10, 10 |
| Supply drop | not recorded -> 9, 9, 9 |
| South arm only, north arm only | lose at wave 5, unchanged |

### Do the choices matter?

Map2's own health, dice off, 2000 cap, the same opener S2 S5 L8 L9
(`Phase2cPlayTests.Build_Plus_Upgrade_Beats_Towers_Only_And_Upgrades_Only_On_Map2`). Lives left (0 = lost):

| Seed, hold | Towers A | Towers B | Upgrades only | Build + upgrade |
|---|---|---|---|---|
| 1, 0 | 6 | 6 | 7 | 7 |
| 1, 1 | 4 | 2 | 0 | 5 |
| 1, 3 | 5 | 3 | 5 | 6 |
| 2, 0 | 6 | 5 | 7 | 7 |
| 2, 1 | 4 | 2 | 0 | 5 |
| 2, 3 | 3 | 3 | 5 | 6 |
| 3, 0 | 5 | 3 | 7 | 7 |
| 3, 1 | 4 | 3 | 3 | 5 |
| 3, 3 | 3 | 3 | 5 | 6 |
| **Average** | 4.44 | 3.33 | 4.33 | **6.00** |

- Towers A: S0 S3, clear 6, L6, clear 7, L7, L4. Towers B: L4, clear 6, L6, clear 7, L7, L1. Upgrades: G2 G5 G2 G5 G8 G9 G8 G9.
  Build + upgrade: G2 G5, clear 6, L6, G2 G5 G8 G9 G6.
- Build + upgrade is 1.56 lives ahead of the best towers-only order and 1.67 ahead of upgrades only; 1.5 was the aim.
- **The margin is thin.** The waves were picked from about 15 variants by this same comparison and these same runs, and
  close neighbours gave 1.44 and less (one Runner fewer in wave 9: 1.44). About eight towers-only and five upgrades-only
  orders were tried; a better one may exist. Towers only still wins the map: it is a worse choice, not a losing one.

### Medic and Raider

- Medic: against Medics made harmless (1 health, no reward, on nearly the same waves, seeds 1 and 3), the real ones cost
  the mix 0.33 lives, towers only 0.33 to 0.50 and upgrades only 1.17. They now cost lives instead of paying for
  themselves, but one Medic in a wave is still a small threat.
- Raider and Railgun: the earlier note depends on spacing. Three Railguns ($900) stop 6 Raiders that come 1.5 s apart, but
  lose two of their three turrets. At 1 s apart they lose all three and leak 2 (seed 1). Both were already so at 160
  health. 200 health means a level 1 Railgun (160 damage) needs two shots; at 160 one was enough.
- New counter test, 12 Raiders 0.6 s apart, $900: 3 Railguns are all destroyed and leak 9; 9 Standards stop them all.
