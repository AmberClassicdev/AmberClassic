**Kayle and Vladimir**
```diff
Champion under Kayle R (Intervention)
- dropped as a target by champions, minions, turrets and monsters
+ stays a target, every hit deals 0
Vladimir W (Sanguine Pool) on a monster camp
- its hits woke the camp, which lost him and healed 5% each time
+ its hits do not wake the camp during the pool, and the camp comes back to him when it ends
```
**Bots**
```diff
Jungle camp the bot loses sight of within 1500 range
- counted as cleared for its whole respawn time
+ stays up, timed only when its team saw it die
Bot whose walk is over but still wants to move
- could stand still for up to 3 s
+ clicks again 0.35 s after its last click
Last hits, damage from other attackers
- counted as soon as their swing could start
+ counted when each hit lands, up to 4 s ahead
Last hits, next minion
- hits now, even if another minion dies before the next swing
+ holds the swing when it would lose a minion
```
**Player tool**
```diff
DXVK files in the game folder
- left in place
+ deleted at each start (DLLs, dxvk.conf, cache, logs)
Other d3d9.dll files
  not touched
```
**Friends (live since 21 December)**
```diff
Friend list
- only accepted friend requests
+ every account is a friend of every other
```
**Download**
<https://github.com/AmberClassicdev/AmberClassic/releases/tag/amberclassic-v132-v2>: Windows server package and Linux player (AppImage). Your player tool updates itself at its next start.
