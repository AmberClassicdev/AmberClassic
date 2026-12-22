## Amber Classic .132 v2.1
Spell hitboxes and spell effects, corrected against recorded games of the original 1.0.0.132 client. Not tried in a real game yet: report anything odd in the bug forum.

**Line missiles (Ezreal Q, Sivir Q, Janna Q, Morgana Q...)**
```diff
When they hit
- as soon as the edge of the missile touches the edge of the target
+ when the head of the missile passes the centre of the target
Hit on a minion, compared with before
+ Ezreal Q: 54 ms later
+ Sivir Q: 102 ms later
+ Janna Q: 220 ms later
Furthest champion hit (centre of a 65 radius champion)
- Ezreal Q 1225 at rank 1, 1325 at ranks 2 to 5
+ Ezreal Q 1100 at rank 1, 1200 at ranks 2 to 5
- Janna Q without charge 1315
+ Janna Q without charge 1100
Width of the missiles
  no change
```
**Damage spells with a cast time around you or in a cone**
```diff
Around you (Amumu E and R, Akali E, Taric W, Morgana R)
- hit the units inside when the cast ends
+ hit the units inside when the cast starts or ends
Cone (Annie W, Cho'Gath W, Kassadin E, Mordekaiser E)
- hit the units inside when the cast starts
+ hit the units inside when the cast starts or ends
Extra reach of a cone on a minion's side
- 51 to 54
+ 57.5
Spells that also take allies (Sivir R, Riven W, Soraka R)
  no change
```
