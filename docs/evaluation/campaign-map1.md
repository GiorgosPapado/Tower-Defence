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
