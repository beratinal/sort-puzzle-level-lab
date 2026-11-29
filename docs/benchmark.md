# BFS vs A* benchmark

Python 3.13.1; random deals, 5 seeds per tier; means per tier.

| Tier (C,K,E) | Min moves | BFS expanded | BFS ms | A* expanded | A* ms | Speed-up |
|---|---|---|---|---|---|---|
| (5,4,1) | unsolvable | 30 | 0.1 | 30 | 0.2 | 0.7x |
| (4,3,2) | 8.0 | 131 | 0.8 | 10 | 0.3 | 2.7x |
| (6,3,2) | 13.4 | 736 | 5.1 | 36 | 0.8 | 6.1x |
| (5,4,2) | 18.0 | 2,016 | 11.4 | 85 | 1.4 | 8.4x |
| (7,4,2) | 26.8 | 9,617 | 74.1 | 543 | 7.9 | 9.3x |
| (6,3,3) | 14.4 | 3,819 | 38.3 | 124 | 3.1 | 12.3x |
| (8,3,3) | 18.0 | 20,132 | 243.9 | 32 | 2.1 | 114.3x |
| (6,4,3) | 20.4 | 35,877 | 351.6 | 202 | 5.6 | 63.3x |
| (8,4,3) | 27.6 | 256,642 | 3224.1 | 1,684 | 42.1 | 76.7x |

Both algorithms return the same minimum move count on every level.
