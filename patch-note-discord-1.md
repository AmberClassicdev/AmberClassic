## Amber Classic .132 v2.4
Controls, minions, attack speed and spells, corrected against recorded games of the original 1.0.0.132 client. Not tried in a real game yet: report anything odd in the bug forum.

**Clicks under crowd control** (stun, root, taunt, fear, knock-up, stasis)
```diff
Move or attack click given while you are controlled
- lost
+ carried out as soon as the control ends
```
A spell pressed while controlled is still refused.

**Champion stats**
```diff
Attack speed gained from levels
- gain x level
+ gain x (level - 1), 1 to 4% less attack speed
Health regeneration under Grievous Wounds
- 25% of normal
+ 50% of normal
```

**Lane minions**
```diff
Minion walking down its lane
- your screen could show it up to 200 units away, then it jumped
+ your screen and the server follow the same path
Minion pushed by a spell
- could stand still in the lane
+ goes back to its lane
Minion that starts an attack while walking
- slides 105 to 130 units further
+ stops (about 2 units)
```

**Monsters**
```diff
Range to share Dragon and Baron experience
- 400
+ 2000
```

**Teleports and blinks**
```diff
When your connection loses the teleport
- the unit slides across the map
+ the unit appears at its new place
```
