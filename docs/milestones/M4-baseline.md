# M4: Baseline of the search planner

The results of the search planner (D19, D20) on all 150 levels without their guards, for comparing the planner on a map of regions (D21) with. Made on 2026-11-28 with the `baseline` command of `C64Bot.Tools` on the branch `archive/search-planner` (commit 504091c), in a Release build, one level after another in one emulator: 8 minutes 29 seconds in all.

Each route is found by `Route.Find` and played by the movement rules. "Finding" is the time spent finding a level's routes, and "Slowest route" the longest it took to find one. Passes and digs are those of the routes played. "Stuck" is where `Route.Find` found no route, with the gold still left.

To make it again, in a separate checkout of the branch:

```powershell
git worktree add ..\c64bot-archive archive/search-planner
dotnet run -c Release --project ..\c64bot-archive\C64Bot\src\C64Bot.Tools -- baseline
```

It writes `pictures\baseline\baseline.md`, and a picture of each level where he got stuck, in the folder it's run in.

## Summary

- **Completed:** 128 of the 150 levels, out of the 137 that can be done without guards.
- **Stuck:** 22 levels. 13 of them have gold that only the guards bring down (25, 30, 48, 49, 59, 64, 92, 98, 115, 136, 137, 139 and 148; see "Levels that can't be done without their guards" in [lode-runner.md](../lode-runner.md)). The other 9 are 40, 66, 84, 86, 96, 101, 114, 126 and 146.
- **On the 128 completed:** 201,893 passes and 1,477 digs, and 178 seconds spent finding routes.
- **On all 150:** 399 seconds spent finding routes. The slowest route took 42.6 seconds (level 84, where it got stuck later).

## Levels

| Level | Result | Gold | Routes | Passes | Digs | Finding (ms) | Slowest route (ms) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | completed | 6 | 7 | 556 | 0 | 421 | 113 |
| 2 | completed | 8 | 9 | 849 | 4 | 175 | 41 |
| 3 | completed | 7 | 8 | 727 | 1 | 119 | 22 |
| 4 | completed | 14 | 15 | 894 | 1 | 241 | 60 |
| 5 | completed | 7 | 8 | 504 | 0 | 86 | 14 |
| 6 | completed | 16 | 17 | 1854 | 24 | 1179 | 866 |
| 7 | completed | 8 | 9 | 801 | 6 | 238 | 92 |
| 8 | completed | 7 | 8 | 1182 | 14 | 1000 | 910 |
| 9 | completed | 4 | 5 | 1442 | 21 | 321 | 140 |
| 10 | completed | 10 | 11 | 951 | 10 | 204 | 69 |
| 11 | completed | 15 | 16 | 861 | 0 | 105 | 10 |
| 12 | completed | 14 | 15 | 1024 | 11 | 258 | 70 |
| 13 | completed | 13 | 14 | 1344 | 0 | 166 | 18 |
| 14 | completed | 12 | 12 | 1150 | 0 | 74 | 9 |
| 15 | completed | 23 | 24 | 1258 | 3 | 399 | 26 |
| 16 | completed | 11 | 12 | 1235 | 6 | 401 | 159 |
| 17 | completed | 10 | 11 | 1988 | 24 | 6905 | 5980 |
| 18 | completed | 9 | 10 | 1440 | 8 | 1243 | 990 |
| 19 | completed | 18 | 19 | 404 | 0 | 106 | 8 |
| 20 | completed | 15 | 16 | 897 | 1 | 224 | 18 |
| 21 | completed | 13 | 14 | 1568 | 9 | 1278 | 1031 |
| 22 | completed | 20 | 21 | 1002 | 1 | 260 | 26 |
| 23 | completed | 16 | 17 | 1905 | 17 | 2544 | 1986 |
| 24 | completed | 11 | 12 | 799 | 7 | 55 | 6 |
| 25 | stuck at G13, 1 gold left (gold only the guards bring down) | 10 | 9 | 1064 | 10 | 131 | 26 |
| 26 | completed | 11 | 12 | 1729 | 16 | 911 | 761 |
| 27 | completed | 20 | 21 | 2733 | 20 | 916 | 458 |
| 28 | completed | 12 | 13 | 1260 | 14 | 1424 | 1268 |
| 29 | completed | 12 | 13 | 1902 | 33 | 184 | 66 |
| 30 | stuck at E17, 4 gold left (gold only the guards bring down) | 18 | 14 | 1227 | 7 | 187 | 16 |
| 31 | completed | 7 | 8 | 446 | 0 | 19 | 3 |
| 32 | completed | 16 | 17 | 1999 | 9 | 3885 | 3047 |
| 33 | completed | 9 | 10 | 1263 | 10 | 110 | 17 |
| 34 | completed | 30 | 27 | 1661 | 1 | 139 | 15 |
| 35 | completed | 24 | 25 | 1157 | 6 | 338 | 22 |
| 36 | completed | 14 | 15 | 1642 | 16 | 2947 | 2675 |
| 37 | completed | 10 | 11 | 1580 | 17 | 463 | 169 |
| 38 | completed | 9 | 10 | 1429 | 14 | 493 | 246 |
| 39 | completed | 9 | 10 | 565 | 0 | 67 | 10 |
| 40 | stuck at C24, 2 gold left | 15 | 13 | 906 | 6 | 25313 | 25061 |
| 41 | completed | 29 | 27 | 1114 | 4 | 208 | 13 |
| 42 | completed | 26 | 27 | 1971 | 11 | 350 | 16 |
| 43 | completed | 11 | 12 | 828 | 4 | 461 | 290 |
| 44 | completed | 6 | 7 | 233 | 0 | 51 | 11 |
| 45 | completed | 14 | 15 | 1784 | 8 | 215 | 54 |
| 46 | completed | 14 | 15 | 1145 | 4 | 249 | 20 |
| 47 | completed | 14 | 15 | 1633 | 19 | 171 | 35 |
| 48 | stuck at K22, 7 gold left (gold only the guards bring down) | 14 | 7 | 641 | 0 | 87 | 14 |
| 49 | stuck at N6, 2 gold left (gold only the guards bring down) | 23 | 17 | 1374 | 5 | 3572 | 3372 |
| 50 | completed | 13 | 14 | 1467 | 4 | 143 | 13 |
| 51 | completed | 13 | 14 | 1022 | 2 | 75 | 8 |
| 52 | completed | 7 | 8 | 779 | 1 | 30 | 8 |
| 53 | completed | 24 | 25 | 2751 | 24 | 535 | 80 |
| 54 | completed | 18 | 19 | 985 | 0 | 488 | 41 |
| 55 | completed | 29 | 30 | 1853 | 15 | 307 | 14 |
| 56 | completed | 27 | 27 | 1372 | 24 | 450 | 55 |
| 57 | completed | 27 | 28 | 807 | 1 | 161 | 8 |
| 58 | completed | 11 | 12 | 1210 | 8 | 154 | 39 |
| 59 | stuck at K15, 1 gold left (gold only the guards bring down) | 24 | 23 | 1634 | 1 | 285 | 58 |
| 60 | completed | 27 | 28 | 3739 | 16 | 533 | 185 |
| 61 | completed | 16 | 17 | 1084 | 2 | 146 | 12 |
| 62 | completed | 16 | 17 | 1207 | 6 | 1800 | 1493 |
| 63 | completed | 7 | 8 | 1143 | 10 | 178 | 67 |
| 64 | stuck at D8, 27 gold left (gold only the guards bring down) | 41 | 14 | 335 | 0 | 73 | 7 |
| 65 | completed | 8 | 9 | 883 | 11 | 55 | 11 |
| 66 | stuck at I13, 1 gold left | 4 | 3 | 477 | 13 | 50 | 29 |
| 67 | completed | 17 | 18 | 1877 | 7 | 195 | 44 |
| 68 | completed | 11 | 12 | 2438 | 11 | 147 | 45 |
| 69 | completed | 14 | 15 | 2266 | 27 | 243 | 59 |
| 70 | completed | 27 | 26 | 1537 | 11 | 143 | 26 |
| 71 | completed | 26 | 27 | 2113 | 17 | 417 | 58 |
| 72 | completed | 17 | 18 | 1614 | 11 | 188 | 15 |
| 73 | completed | 16 | 17 | 1968 | 6 | 136 | 14 |
| 74 | completed | 9 | 10 | 1595 | 22 | 879 | 682 |
| 75 | completed | 11 | 12 | 1091 | 0 | 138 | 26 |
| 76 | completed | 13 | 14 | 1724 | 15 | 151 | 26 |
| 77 | completed | 31 | 32 | 2256 | 65 | 876 | 238 |
| 78 | completed | 11 | 12 | 1186 | 6 | 192 | 34 |
| 79 | completed | 12 | 13 | 1689 | 25 | 1450 | 1142 |
| 80 | completed | 16 | 17 | 2027 | 13 | 161 | 37 |
| 81 | completed | 32 | 33 | 2244 | 16 | 344 | 41 |
| 82 | completed | 19 | 20 | 1003 | 1 | 180 | 21 |
| 83 | completed | 19 | 20 | 1712 | 3 | 286 | 101 |
| 84 | stuck at M10, 5 gold left | 17 | 12 | 813 | 12 | 42802 | 42554 |
| 85 | completed | 17 | 18 | 1959 | 14 | 27769 | 26156 |
| 86 | stuck at O14, 1 gold left | 10 | 9 | 2223 | 28 | 35707 | 29550 |
| 87 | completed | 52 | 53 | 1062 | 0 | 552 | 14 |
| 88 | completed | 17 | 18 | 2506 | 37 | 6310 | 4028 |
| 89 | completed | 33 | 34 | 1754 | 11 | 908 | 381 |
| 90 | completed | 19 | 20 | 1595 | 7 | 370 | 40 |
| 91 | completed | 9 | 10 | 1349 | 17 | 212 | 47 |
| 92 | stuck at H12, 7 gold left (gold only the guards bring down) | 10 | 3 | 304 | 2 | 29196 | 29101 |
| 93 | completed | 10 | 11 | 1207 | 18 | 311 | 60 |
| 94 | completed | 37 | 27 | 2022 | 15 | 2607 | 2177 |
| 95 | completed | 12 | 13 | 1266 | 2 | 105 | 32 |
| 96 | stuck at C24, 3 gold left | 22 | 19 | 1345 | 11 | 10178 | 7753 |
| 97 | completed | 24 | 25 | 652 | 0 | 75 | 4 |
| 98 | stuck at L1, 1 gold left (gold only the guards bring down) | 22 | 21 | 1566 | 22 | 1690 | 821 |
| 99 | completed | 12 | 13 | 2076 | 28 | 395 | 103 |
| 100 | completed | 22 | 23 | 1830 | 14 | 183 | 11 |
| 101 | stuck at C26, 1 gold left | 23 | 22 | 1934 | 44 | 31635 | 29150 |
| 102 | completed | 15 | 16 | 1665 | 2 | 297 | 69 |
| 103 | completed | 18 | 19 | 1759 | 3 | 214 | 36 |
| 104 | completed | 7 | 8 | 849 | 12 | 103 | 22 |
| 105 | completed | 22 | 23 | 1513 | 1 | 212 | 17 |
| 106 | completed | 11 | 12 | 1727 | 19 | 960 | 773 |
| 107 | completed | 40 | 41 | 1586 | 35 | 739 | 241 |
| 108 | completed | 49 | 50 | 2330 | 5 | 670 | 96 |
| 109 | completed | 15 | 16 | 1329 | 5 | 126 | 11 |
| 110 | completed | 39 | 40 | 2637 | 23 | 505 | 71 |
| 111 | completed | 18 | 19 | 1443 | 0 | 200 | 17 |
| 112 | completed | 14 | 15 | 2744 | 31 | 1281 | 639 |
| 113 | completed | 15 | 16 | 1997 | 10 | 2178 | 1813 |
| 114 | stuck at K23, 2 gold left | 24 | 22 | 1673 | 33 | 36182 | 35747 |
| 115 | stuck at D15, 2 gold left (gold only the guards bring down) | 26 | 24 | 1464 | 7 | 266 | 13 |
| 116 | completed | 30 | 31 | 1593 | 4 | 310 | 52 |
| 117 | completed | 22 | 23 | 2008 | 9 | 249 | 14 |
| 118 | completed | 30 | 22 | 2661 | 0 | 750 | 79 |
| 119 | completed | 22 | 23 | 2399 | 17 | 542 | 183 |
| 120 | completed | 18 | 19 | 1658 | 19 | 455 | 141 |
| 121 | completed | 34 | 34 | 2296 | 0 | 146 | 8 |
| 122 | completed | 11 | 12 | 1741 | 5 | 1121 | 606 |
| 123 | completed | 11 | 12 | 1843 | 21 | 170 | 27 |
| 124 | completed | 22 | 23 | 2165 | 15 | 2081 | 1211 |
| 125 | completed | 14 | 15 | 2400 | 37 | 2620 | 701 |
| 126 | stuck at B12, 12 gold left | 32 | 20 | 1904 | 15 | 1837 | 1296 |
| 127 | completed | 10 | 11 | 2250 | 15 | 6407 | 3975 |
| 128 | completed | 17 | 18 | 1595 | 15 | 227 | 16 |
| 129 | completed | 24 | 25 | 2328 | 17 | 414 | 41 |
| 130 | completed | 14 | 15 | 2012 | 29 | 257 | 90 |
| 131 | completed | 11 | 12 | 1220 | 15 | 183 | 62 |
| 132 | completed | 33 | 34 | 1467 | 1 | 387 | 21 |
| 133 | completed | 14 | 13 | 2307 | 5 | 284 | 46 |
| 134 | completed | 10 | 11 | 919 | 9 | 78 | 9 |
| 135 | completed | 17 | 18 | 1866 | 12 | 250 | 38 |
| 136 | stuck at H0, 18 gold left (gold only the guards bring down) | 22 | 4 | 170 | 0 | 20 | 5 |
| 137 | stuck at O0, 6 gold left (gold only the guards bring down) | 28 | 22 | 1120 | 6 | 740 | 323 |
| 138 | completed | 19 | 20 | 2407 | 16 | 310 | 54 |
| 139 | stuck at N4, 1 gold left (gold only the guards bring down) | 16 | 15 | 1711 | 15 | 241 | 43 |
| 140 | completed | 9 | 10 | 1255 | 6 | 86 | 17 |
| 141 | completed | 6 | 7 | 3564 | 68 | 40115 | 21162 |
| 142 | completed | 32 | 33 | 2362 | 40 | 28004 | 22833 |
| 143 | completed | 16 | 17 | 1239 | 8 | 137 | 10 |
| 144 | completed | 25 | 26 | 1642 | 6 | 367 | 132 |
| 145 | completed | 23 | 24 | 1033 | 2 | 188 | 11 |
| 146 | stuck at L14, 14 gold left | 20 | 6 | 737 | 20 | 1646 | 1343 |
| 147 | completed | 10 | 11 | 1227 | 7 | 384 | 258 |
| 148 | stuck at O15, 16 gold left (gold only the guards bring down) | 16 | 0 | 0 | 0 | 1 | 1 |
| 149 | completed | 25 | 26 | 2568 | 15 | 286 | 42 |
| 150 | completed | 50 | 51 | 1660 | 1 | 719 | 45 |
