# Campaign Map1: tuning record (Phase 2a)

Scripted build orders on fixed seeds 1-3 (enemy health jitter 5%), no AI, headless fixed-step clock.
Tests: `CampaignBalanceTests` (PlayMode). Tuning aid: `CampaignExplore` (explicit). Numbers live in `MapDefinition.Map1`.
These pin the current tuning, not "correct" balance.

## Numbers

- Start money 300, 10 lives, 5 s between waves, 10 waves, one route (about 84 world units), 14 pads.
- Pads (cell, price): 11 open; locked (rubble): (5,3) $70, (5,5) $70, (9,5) $100.
- Turret prices unchanged from classic: Standard $100, Missile $200, Laser $250.
- Enemies (hp, speed, armour, reward): Grunt 110, 6.5, 0, $18. Swarm 35, 6.5, 0, $10. Runner 70, 15, 0, $18.
  Plated 200, 4.5, 40, $70. Tank 500, 3.8, 0, $70. Boss 1400, 3.0, 28, $250.
- Waves: 4 Grunt / 8 Swarm / 6 Grunt + 3 Runner / 3 Plated / 10 Swarm + 1 Plated / 6 Runner + 5 Grunt /
  2 Tank + 3 Plated / 20 Swarm + 6 Grunt / 2 Tank + 4 Plated + 5 Runner / 10 Swarm + 3 Plated + Boss.

## Results

| Build | Seeds | Result |
|---|---|---|
| Standard-only spam (11 Standards, every open pad) | 1, 2, 3 | loses (all 10 lives gone by wave 10) |
| Stated mixed build: S2 S8 S9 L3 M5, clear pads 4 and 7, L4 L7, M12 L6 L10 M13 L1 | 1, 2, 3 | wins with 5, 3, 3 lives left |
| 3 Lasers alone vs the first Plated wave | 1, 2, 3 | 0 leaks |
| 4 Missiles alone vs the first Swarm wave | 1, 2, 3 | 0 leaks (3 Missiles still leak 2) |
| 2 Lasers alone vs the first Runner wave | 1, 2, 3 | 0 leaks |
| 8 Standards vs the first Plated wave | 1 | 3 leaks (armour 40 blunts them) |

Pad letters: S Standard, M Missile, L Laser; the number is the pad index in the definition.

## Phase 2b: upgrades, sell, targeting, early-call bonus

No retuning: Map1's numbers are unchanged and the 2a tests above still pass (spam loses, mixed wins, counters work).
Upgrades only add options; the 2a builds never upgrade.

Numbers at the time (upgrade prices and level 3 factors changed in gameplay phase 6, below):
- Upgrade price: level 2 costs 60% of the turret price, level 3 costs 90%
  (Standard 60 / 90, Missile 120 / 180, Laser 150 / 225). Level 2 / 3: damage x1.5 / x2.2, range x1.1 / x1.2, fire rate x1.1 / x1.25 (bullet turrets).
- Sell: 70% of all money spent on that pad's turret, rounded down (a level 3 Standard: 250 spent, 175 back).
- Targeting: Closest (default), First, Strongest; read at the turret's next retarget (every 0.5 s).
- Early call: up to $15, `floor(15 * time left / break)`, paid once per wave, $0 once the countdown has ended or a wave is spawning.

Fixed-seed comparison (`CampaignBalanceTests.Build_Plus_Upgrade_Beats_...`, seeds 1-3, spending capped at 2000, same first five towers S2 S8 S9 L3 M5 = 750):

| Strategy (after the opener) | Spent | Result (lives left, all seeds) |
|---|---|---|
| More towers only: L6 L10 M12 M13 L1 S1 S0 | 1900 | wins, 3 |
| Upgrades only: L3 x2, M5 x2, S2 x2, S8 x2, S9 x2 (10 upgrades) | 1875 | wins, 5 |
| Build + upgrade: L6 L10, then L3 x2, L6, L10 upgrades | 1925 | wins, 6 |

Finding, stated plainly: at lower caps (1250-1500) upgrades alone already match or beat the mixes tried
(5 lives), so the mix wins only at the higher cap, where upgrades-only runs out of useful upgrades.
Upgrades are the stronger lever per dollar on Map1; if playtest 1 shows the map is too easy once players upgrade,
raise the upgrade prices or lower the level 3 factors in `TurretUpgrades`.

## Build and upgrade time (gameplay phase 1)

Turrets now take 2-5 s to build and are offline 3-7 s while upgrading (`TurretSpec`); the first wave waits for the
first finished turret. Map numbers and the stated orders are unchanged; seeds 1-3, scripted orders run one after
another and an upgrade order waits for the turret to be ready.

| Build | Before (lives left) | After (lives left) |
|---|---|---|
| Standard-only spam | loses | loses |
| Stated mixed build | wins with 5, 3, 3 | wins with 2, 2, 2 |

The margin of the stated build is now small. Not retuned; balance is phase 6.

## Turret health (gameplay phase 2)

Retune: Map1 enemy health down about 7% (Grunt 110 -> 102, Swarm 35 -> 32, Runner 70 -> 65, Plated 200 -> 185,
Tank 500 -> 460, Boss 1400 -> 1300). Start money stays 300. After build time the stated build won with only 2 lives.
Standard-only spam still loses (seeds 1-3); the stated build now wins with 3, 3, 3.
Raising money instead (350) would have let a player clear all rubble and still afford a turret. Map2 keeps the old
health values. No Raider appears on Map1.

## Dice (gameplay phase 3)

Each face was forced on all three rolls (waves 3, 6 and 9), seeds 1-3, with the stated builds of Map1 and Map2.

Retune: Hardened armour bonus **+10 -> +5**. At +10 the stated build lost on every seed of both maps (Map1 at wave 6,
Map2 at wave 6 or 9). No map, price or enemy number changed.

| Forced face | Map1 lives left (seeds 1, 2, 3) | Map2 lives left (seeds 1, 2, 3) |
|---|---|---|
| Overdrive | 3, 3, 2 | 2, 2, 2 |
| Hardened (+5) | 2, 3, 2 | 2, 2, 1 |
| Regeneration | 2, 5, 5 | 6, 5, 3 |
| Short circuit | 4, 4, 4 | 10, 10, 10 |
| Rust | 5, 5, 5 | 10, 10, 10 |
| Supply drop | 6, 6, 6 | 9, 9, 9 |

The bad faces leave a small margin when all three rolls show them. A real run rerolls or meets a mix. Balance is phase 6.

## Upgrade balance (gameplay phase 6, first call)

Changed, for every campaign map (`TurretUpgrades`, and the level 3 prefabs built from it); level 1 and 2 stats, map
numbers, enemies and dice are unchanged:

| Value | Old | New |
|---|---|---|
| Level 2 / 3 price, % of turret price | 60 / 90 | 70 / 120 |
| Standard; Missile; Laser upgrade prices | 60/90; 120/180; 150/225 | 70/120; 140/240; 175/300 |
| Repair station; Frost; Railgun upgrade prices | 90/135; 105/158; 180/270 | 105/180; 122/210; 210/360 |
| Level 3 damage, range, fire rate factors | 2.2, 1.2, 1.25 | 2.0, 1.15, 1.2 |
| Level 3 shot damage: Standard; Missile; Railgun | 53; 99; 352 | 48; 90; 320 |
| Level 3 Laser damage per second | 114 | 104 |

Comparison (`CampaignBalanceTests.Build_Plus_Upgrade_Beats_Towers_Only_And_Upgrades_Only_Over_27_Runs`): seeds 1-3, the
spawner held back 0, 1 or 3 frames, spending cap 2000, dice off, the same opener S2 S8 S9 L3 M5.

- Towers only: L6 L10 M12 M13 L1 S1 S0. Upgrades only: L3 x2, M5 x2, S2 x2, S8 x2, S9 x2. Both unchanged.
- Build + upgrade, **new order**: L3 upgrade, clear pad 4, L4, L4 upgrade, M5 x2, L6. The old order (L6 L10, then upgrades)
  lost on all three seeds with the new numbers (hold 0, map health). About 15 mixed orders were tried to find this one.
- **Enemy health x1.15 for all three strategies, in this test only.** Map1's own enemy health is unchanged.

Lives left, x1.15 health (0 = lost), old numbers -> new numbers:

| Seed, hold | Towers only | Upgrades only | Build + upgrade |
|---|---|---|---|
| 1, 0 | 0 -> 0 | 2 -> 1 | 2 -> 3 |
| 1, 1 | 2 -> 2 | 4 -> 1 | 5 -> 5 |
| 1, 3 | 0 -> 0 | 1 -> 0 | 3 -> 3 |
| 2, 0 | 0 -> 0 | 2 -> 1 | 2 -> 3 |
| 2, 1 | 1 -> 1 | 4 -> 2 | 5 -> 5 |
| 2, 3 | 0 -> 0 | 1 -> 0 | 3 -> 3 |
| 3, 0 | 0 -> 0 | 0 -> 1 | 2 -> 3 |
| 3, 1 | 1 -> 1 | 1 -> 1 | 4 -> 4 |
| 3, 3 | 0 -> 0 | 1 -> 0 | 3 -> 3 |
| **Average** | 0.44 -> 0.44 | 1.78 -> 0.78 | 3.22 -> 3.56 |

With the old numbers the test fails (run once): build + upgrade is 1.44 lives ahead of upgrades only, 1.5 are needed.
That is a narrow failure. With the new numbers it is 2.78 ahead of upgrades only and 3.11 ahead of towers only.

**At the map's real health the margin is not met:** the same 27 runs with the new numbers average 3.00 (towers only),
4.78 (upgrades only) and 5.33 (build + upgrade), so there the mix is only 0.56 lives better than upgrades alone.

Dice off, seeds 1-3: Standard-only spam still loses; the stated build still wins with 3, 3, 3. Neither upgrades. The
stated build also wins with each face forced on all three rolls:

| Forced face | Map1 lives left (seeds 1, 2, 3) |
|---|---|
| Overdrive | 3, 3, 2 |
| Hardened | 2, 3, 2 |
| Regeneration | 2, 5, 5 |
| Short circuit | 4, 4, 4 |
| Rust | 5, 5, 5 |
| Supply drop | 6, 6, 6 |

`TurretCounterTests` still pass; their builds use level 1 turrets only, so they do not test the new upgrade numbers.

### After the Overdrive change (second call)

Overdrive speed +25% -> +20% on every campaign map. No Map1 number changed. With Overdrive forced, the stated build
still wins on seeds 1-3, with 2, 2, 2 lives (was 3, 3, 2): slower robots did not give more lives here. The other five
faces are the same as in the table above.
