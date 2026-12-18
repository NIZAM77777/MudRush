| # | Level | Result | Time (s) | Target (s) | Coins | Respawns | Notes |
|---|-------|--------|----------|------------|-------|----------|-------|
| 1 | forest_01 | PASS | 13.5 | 32 | 16/19 | 0 | x=150.6 |
| 2 | forest_02 | PASS | 17.6 | 38 | 18/19 | 0 | x=178.5 |
| 3 | forest_03 | PASS | 25.1 | 42 | 16/18 | 0 | x=204.1 |
| 4 | forest_04 | PASS | 21.6 | 46 | 13/15 | 1 | x=205.3 |
| 5 | forest_05 | PASS | 27.4 | 50 | 14/18 | 0 | x=187.3 |
| 6 | forest_06 | PASS | 24.0 | 58 | 16/20 | 0 | x=229.7 |
| 7 | forest_07 | PASS | 21.1 | 62 | 22/28 | 0 | x=203.3 |
| 8 | forest_08 | PASS | 19.4 | 64 | 12/19 | 0 | x=204.0 |
| 9 | forest_09 | PASS | 27.6 | 66 | 18/25 | 0 | x=205.7 |
| 10 | forest_10 | PASS | 37.0 | 92 | 32/42 | 0 | x=307.8 |
| 11 | desert_01 | PASS | 13.5 | 36 | 16/19 | 0 | x=144.6 |
| 12 | desert_02 | PASS | 24.9 | 40 | 14/21 | 0 | x=176.4 |
| 13 | desert_03 | PASS | 24.4 | 46 | 14/15 | 0 | x=178.6 |
| 14 | desert_04 | PASS | 23.8 | 52 | 20/30 | 0 | x=197.2 |
| 15 | desert_05 | PASS | 21.2 | 56 | 17/25 | 0 | x=202.5 |
| 16 | desert_06 | PASS | 22.9 | 58 | 14/19 | 0 | x=185.7 |
| 17 | desert_07 | PASS | 23.6 | 60 | 21/29 | 0 | x=219.9 |
| 18 | desert_08 | PASS | 39.8 | 64 | 20/28 | 0 | x=243.7 |
| 19 | desert_09 | PASS | 31.7 | 66 | 26/28 | 3 | x=236.0 |
| 20 | desert_10 | PASS | 43.2 | 96 | 27/40 | 0 | x=297.1 |

**Summary:** 20 / 20 playable levels complete with the base bike (Trail Starter, no
upgrades) under autopilot. Times above are the autopilot's optimal-line runs; after
this run the per-level 3-star target times were tightened to roughly 1.45x the
autopilot time (see `AgentScripts/tune_targets.py`), so the "Target (s)" column shows
the pre-tuning values. Hazard levels (forest_09/10, desert_09/10) were made fair by
capping spiked-rock height so a careful pass clears them and a nose-first hit still
crashes. Validated with the fixed autopilot rig on Unity 6000.3.11f1.
