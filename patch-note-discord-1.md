## Amber Classic .132 v2
Server update. The spell, animation and combat changes come from recorded games of the original 1.0.0.132 client. They passed our automated tests but have not been played yet: report anything odd in the bug forum.

**Spells**
```diff
Order given during a cast that can't be cancelled (move, attack, next spell)
- leaves at least 100 ms after the cast ends
+ leaves on the first server step at least 5 ms after the cast ends
Instant champion spell pressed during another spell's cast
- goes off at once, inside that cast
+ goes off right after that cast
Summoner spells and items during a cast
  no change, they still go off at once
```
**Animations and effects**
```diff
Animations stopped by a spell script (blend or hard cut)
- swapped: a blend was sent as a cut, a cut as a blend
+ sent as the script says
Cast animation of Ezreal Q and W, Sivir Q, Blitzcrank Q, Gragas Q, Dr. Mundo Q
- cut by your next order
+ plays to its end
Effects a script replaces while the buff is still on (Fizz E, Garen W, Jax W...)
- removed when the buff ends
+ play to their own end
Spell hit effects
- placed in the world at the point of the hit
+ attached to the unit hit
Spell hit effects on a killing blow
- attached to nothing
+ attached to the unit that dies
```
