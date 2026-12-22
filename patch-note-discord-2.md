**Jungle camps, time between two attacks**
```diff
Small wolf
- 1.520 s
+ 1.556 s
Ancient Golem
- 1.632 s
+ 1.677 s
Lizard Elder
- 1.600 s
+ 1.630 s
Young Lizard
- 1.472 s
+ 1.500 s
Big wraith
- 1.568 s
+ 1.605 s
```
**Items**
```diff
Item pressed while a spell is being cast
- used at once
+ used when the cast ends
```
**Network**
```diff
Health, mana and stats on your screen
- updated every 167 ms
+ updated every 133 ms
Late connection (loading, reconnecting, lag)
- the server could drop health, stats and movement updates
+ it no longer drops them
```
**Spell effects**
Extra effects that the original server never sent:
```diff
- Karma W on an enemy (sound)
- Ahri W and R with her passive ready
- Jax Q with W active
- Orianna walking onto her ball
- Blitzcrank's passive when it triggers (hits on the shield still show)
- Dominion: gold effect when a point is captured
+ all removed
```
