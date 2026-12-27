## Amber Classic .132 v2.6
One correction, for Dominion. Not tried in a real game yet: report anything odd in the bug forum.

**Dominion minions**
```diff
Minion that was stunned, rooted, feared or pushed
- forgets its capture point and walks across the map to the enemy base
+ goes on to its capture point when the effect ends
```
Summoner's Rift and Twisted Treeline minions already did this and do not change.
