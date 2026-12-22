## Amber Classic .132 v2.2
Turrets, minions, jungle camps and network, checked again against 264 recorded games of the original 1.0.0.132 client. Not tried in a real game yet: report anything odd in the bug forum.

**Turrets**
```diff
Time between two shots, Summoner's Rift
- 1.30 s for the first 10 minutes, then 1.20 s
+ depends on how many turrets stand on the map (both teams, fountains included)
+ 24: 1.30 s, 22: 1.20 s, 20: 1.08 s, 16: 1.30 s, 12: 1.56 s, 8: 1.30 s, 5: 0.98 s
Time between two shots, Twisted Treeline
- 1.20 s
+ 12 turrets: 1.56 s, 10: 1.33 s, 8: 1.30 s, 6: 1.16 s, 4: 0.96 s
Range on a melee or caster minion
- 874
+ 886
Range on a cannon or super minion
- 894
+ 903
Range on Ashe or Ezreal
- 876
+ 903
Switch to a champion who hits an ally (Summoner's Rift)
- only within 750 + the champion's size
+ anywhere in the turret's range
```
The new range applies on Summoner's Rift, the Twisted Treeline and the Winter Rift.
**Minions**
```diff
Targeted spell on an enemy champion
- draws the enemy minions on you
+ does not (basic attacks and area spells still do)
Turn to the next point of the lane
- 311 range before the point
+ up to 500 range before it
```
