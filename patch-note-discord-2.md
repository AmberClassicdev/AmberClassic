**Kayle and Vladimir**
```diff
Champion under Kayle R (2 / 2.5 / 3 s)
- champions, minions, turrets and monsters drop them as a target
+ can still be attacked, every hit deals 0
Vladimir W (2 s) on a jungle camp
- its hits wake the camp, which heals 5% of its health 5 times (25%)
+ its hits don't wake the camp, which heals 5% 4 times (20%)
End of Vladimir W
- the camp does not come back to him
+ monsters within 350 range attack him again
```
**Bots**
```diff
Jungle camp the bot loses sight of within 1500 range
- counted as cleared for its whole respawn time (wraiths 50 s, wolves and golems 60 s, blue and red 300 s)
+ counted as up, unless its team saw it die (seen less than 1 s before)
Bot that stops more than 200 range from where it wants to go
- can stand still for about 3 s
+ moves again 0.35 s after its last click
Last hits, expected minion health (bench test, not real games)
- wrong by 10 HP on average, more than 8 HP too low 34.6% of the time
+ wrong by 1.7 HP on average, more than 8 HP too low 7.7% of the time
Last hits, how far ahead bots count incoming damage
- until their own attack lands
+ 4 s
Last hits, next minion
- hit now, even if it makes them miss another minion
+ hold the attack, or wait up to 0.5 s for a minion about to be ready
```
**Game folder**
```diff
DXVK files (DLLs, dxvk.conf, cache, logs)
- left in place
+ deleted each time you start the game
```
**Friends (live since 21 December)**
```diff
Friend list
- only accepted friend requests
+ every account is a friend of every other
```
Your player tool updates itself at its next start.
