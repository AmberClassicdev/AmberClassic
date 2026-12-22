**Kayle and Vladimir**
```diff
Champion under Kayle R (Intervention)
- champions, minions, turrets and monsters stopped attacking them
+ can still be attacked, every hit deals 0
Vladimir W (Sanguine Pool) on a jungle camp
- woke the camp, which lost him and healed 5% each time
+ does not wake the camp during the pool, and the camp comes back to him when it ends
```
**Bots**
```diff
Jungle camp the bot loses sight of within 1500 range
- counted as cleared for its whole respawn time
+ still counted as up, unless its team saw it die
Bot that has finished walking but still wants to move
- could stand still for up to 3 s
+ moves again 0.35 s after its last click
Last hits, damage from other attackers
- counted too early, so bots hit the minion too soon
+ counted when each hit lands
Last hits, next minion
- hit now, even if it made them miss another minion
+ hold the attack when it would lose a minion
```
**Game folder**
```diff
DXVK files in the game folder
- left in place
+ deleted each time you start the game
```
**Friends (live since 21 December)**
```diff
Friend list
- only accepted friend requests
+ every account is a friend of every other
```
Nothing to download: your game updates itself the next time you start it.
