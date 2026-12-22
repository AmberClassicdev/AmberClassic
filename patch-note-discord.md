## Amber Classic .132 v2.3
Potions, items and channels, corrected against 264 recorded games of the original 1.0.0.132 client. Not tried in a real game yet: report anything odd in the bug forum.

**Channels** (Recall, Meditate, Drain, Death Lotus, Absolute Zero, Monsoon...)
```diff
Potion or item used during your own channel
- the channel goes on
+ the channel stops, the potion or item still works, the spell keeps its cooldown
Summoner spell used during your own channel
- the channel stops
+ the channel goes on (Flash still stops it)
```
Channels that cannot be cancelled go on when you drink a potion, as before: Karthus R, Warwick R, Caitlyn R, Fiddlesticks R.

**Potions and elixirs**
```diff
Time before you can use the same slot again
- never reduced by cooldown reduction
+ reduced by cooldown reduction
Potion with 10% cooldown reduction
- 1 s
+ 0.9 s
Elixir of Brilliance with 40% cooldown reduction
- 12 s
+ 7.2 s
```
The cooldowns of active items (Zhonya's Hourglass, Youmuu's Ghostblade, Quicksilver Sash...) are not reduced, as before.
