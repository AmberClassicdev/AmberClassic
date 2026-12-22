## Amber Classic .132 v2
The spell, animation and combat changes follow recorded games of the original 1.0.0.132 client. They are new and have not been played much yet: report anything odd in the bug forum.

**Spells**
```diff
Move, attack or spell order given during a cast you can't cancel
- starts at least 0.1 s after the cast ends
+ starts almost at once after the cast ends
Instant spell pressed while your champion is casting another one
- goes off at once, in the middle of that cast
+ goes off right after that cast
Summoner spells and items during a cast
  no change, they still go off at once
```
**Animations and effects**
```diff
Animations ended by a spell
- smooth endings were cut short, sharp endings were smoothed
+ each one ends the way the spell wants
Cast animation of Ezreal Q and W, Sivir Q, Blitzcrank Q, Gragas Q, Dr. Mundo Q
- cut by your next order
+ plays to its end
Some spell effects (Fizz E, Garen W, Jax W...)
- disappeared as soon as the buff ended
+ play to their end
Spell hit effects
- stayed at the point of the hit
+ follow the unit that was hit
Spell hit effects on a killing blow
- stayed at the point of the hit
+ follow the unit that dies
```
