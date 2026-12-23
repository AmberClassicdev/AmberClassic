**Update, 23 December 2026** · Amberline 150 build 0.1.31

Red is before (0.1.30), green is now. Nothing in this list has been checked in the real client yet. Please report what looks wrong.

**Jungle monsters: two rules of 1.0.0.152, on purpose**
This is not how 1.0.0.150 played. We chose the rules of 1.0.0.152 instead.
```diff
- A camp monster kept the first unit that hit it, and Elise's spiderlings were almost never attacked
+ When it is hit, it turns to the closest enemy, if that one is more than 25 closer than its target. Champions, pets, clones, traps and wards it can see all count
- When its target was lost, it looked only among those who had hit it
+ It takes the closest enemy near the camp
- After 2 or 3 changes of target caused by its leash, it went home
+ After about 10 changes of target, whatever the cause
- Their attacks dealt the same damage to every unit
+ 50% more to anything that is not a champion: pets, clones, traps, minions
```
The 50% applies to the monsters of Summoner's Rift, Dragon and Baron included (their attacks only, not their other spells). The camps of the Twisted Treeline and Vilemaw keep their damage.

---
**Bots, on Summoner's Rift, Autumn and Winter**
```diff
- With one lane open, they went for the nexus turrets with even numbers while the side lanes still had all their turrets
+ Without an extra player alive or Baron, they take the turrets of the other lanes first. The inhibitor itself is still taken at once
```
Test games between two teams of bots of the same level, average length. Summoner's Rift:
```diff
- Hard, 32 games: 37.6 minutes. Normal, 16 games: 38.5. Easy, 16 games: 48.5
+ Hard: 31.6 minutes. Normal: 32.8. Easy: 41.7
```
Autumn and Winter, hard bots only, 16 games:
```diff
- 37.2 minutes, 1 with no winner after 45 minutes
+ 28.7 minutes, every game has a winner
```
In the Autumn and Winter test games only the junglers had Flash, unlike in real games, so the real gain may differ. Hard bots are not shown to be stronger: 9 games won and 7 lost against the previous bots.

**Player app**
```diff
- The game, the languages and the Autumn and Winter maps were downloaded over one connection
+ Over four at once. As before, a cancelled or cut download continues where it stopped
```
This should help most if you are far from the server. We have not measured it from outside Europe. The app updates by itself the first time you start it after the server restart for this version.

---
**Rengar**
```diff
- Savagery (Q) ended his stealth (R) at once
+ The stealth stays until the attack is launched or his leap begins
- His leap ended the stealth at the landing
+ It ends it as the leap begins
```
Measured on Riot's replays, most of them from 1.0.0.151.

**Armor and penetration, from Riot's replays of 1.0.0.150 and 1.0.0.151**
```diff
- Armor and magic penetration also worked on turrets, inhibitors and the nexus
+ They do nothing to buildings
- Turrets ignored 20% of a champion's armor
+ 30%, so turrets hurt more
- Two percent armor reductions on one target were added together
+ They multiply, so stacked reductions remove a little less armor
```

**Two models that should be hidden**
```diff
- After a champion took a health relic (Dominion, Proving Grounds), a mounted soldier stood in its place
+ Nothing is left there
- Galio's Righteous Gust (E) could leave an invisible helper unit drawn
+ It stays hidden
```

**Bots: spells**
```diff
- Master Yi used Meditate at full health
+ Only under 65% health
- Diana used Moonfall with no champion in range
+ Only to catch a champion she sees within 400
```
**Bots: Dominion, hard only**
```diff
- They left even fights early
+ They join an even fight and stay in it longer. A lost fight is still left
```
In test games against the previous hard bots, they won 24 and lost 8.

**Setup**
```diff
- If a downloaded file did not pass its check, Try again used the same file list, so it could fail again and again
+ Try again asks the server for its list again
```
