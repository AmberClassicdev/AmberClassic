## Amber Classic .132 v2
The spell, animation and combat changes follow recorded games of the original 1.0.0.132 client. They have not been played much yet: report anything odd in the bug forum.

**Spells**
```diff
Move, attack or spell order given during a cast you can't cancel
- waits 100 ms after the cast, then the next server step (one every 33 ms)
+ waits 5 ms after the cast, then the next server step
Instant spell pressed during another spell's cast
- goes off at once, in the middle of that cast
+ goes off right after that cast, with the same 5 ms wait
Summoner spells and items during a cast
  no change, they still go off at once
```
**Animations and effects**
```diff
Animations ended by a spell
- smooth endings were cut, sharp endings were smoothed
+ each one ends the way the spell wants
Cast animation of Ezreal Q and W, Sivir Q, Blitzcrank Q, Gragas Q, Dr. Mundo Q
- cut by your next order
+ plays to its end
Fizz E jump effect
- removed after 0.47 s
+ plays to its end
Garen W effect
- removed after 3 s
+ plays to its end
Garen R cast effect
- removed after 1 s
+ plays to its end
Riven W, two effects
- removed after 0.23 s
+ play to their end
Jax W weapon effect
- removed when the hit lands
+ plays to its end
Spell hit effects, also on a killing blow
- stay at the point of the hit
+ follow the unit that was hit
```
