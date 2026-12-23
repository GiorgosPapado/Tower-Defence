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
