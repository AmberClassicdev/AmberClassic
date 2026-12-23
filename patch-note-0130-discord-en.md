**Update, 23 December 2026** · Amberline 150 build 0.1.30

Red is before (0.1.29), green is now. The rules come from 62 recordings of games on Riot's servers, mostly in 1.0.0.151 (55, against 7 in 1.0.0.150), and from the 1.0.0.150 files. The effects were also checked in recordings from 1.0.0.144 to 1.0.0.152. The bots were measured in games between bots only. Nothing in this list has been checked in the real client yet. Please report what looks wrong.

**Custom games**
```diff
- The old Twisted Treeline was a line in the pick type list, in blind pick only
+ It has its own tile, "The Twisted Treeline (Old)", in blind pick, draft or All Random
- The Add Bot button was missing on the Proving Grounds and the old Twisted Treeline
+ It is there in every custom game
```
The button and the "(Old)" need the new player app, which updates by itself at its next start.

---
**Rules, from Riot's recordings**
```diff
- Attack speed from levels: the gain started at level 1
+ It starts at level 2, so every champion attacks a little slower at the same level
- Experience of the Dragon, Baron and Vilemaw: shared with allies within 400
+ Within 2000 (Vilemaw: from its game file only, no recording shows it)
- An item used during a spell's cast time went out at once
+ It waits for the end of the cast time
- An item did not stop your own channel
+ It stops it. Health and mana potions do not
- Potions, elixirs, Oracle's and wards: cooldown reduction did not count for their short cooldown
+ It counts. Items such as Zhonya's Hourglass keep their full cooldown, as before
- Any summoner spell stopped Recall and other channels
+ Only Flash and Teleport do
- Units made by a spell (Teemo's mushrooms, Elise's spiderlings, Malzahar's voidlings, Zyra's plants) had no health regeneration of their own
+ They regenerate as their files say. Wards and Yorick's ghouls do not
```
**Champions**
```diff
- Viktor, Augment: Power: Power Transfer gave no movement speed
+ +30% for 3 s, as its tooltip says (already on our server since a hotfix on 23 December)
- Volibear W: only one team saw the bite effect
+ Both teams see it
- Malzahar Q, Kog'Maw E, LeBlanc W, Jax E and Wukong Q: each had one extra effect that Riot's servers did not send to players
+ Removed
- Viktor R: when Chaos Storm ended, one of Maokai's saplings appeared where the storm was
+ Nothing appears (already on our server since a hotfix on 23 December)
```
---
**Bots: they finish games**
Games between two teams of hard bots, same seeds before and now:
```diff
- Summoner's Rift: 38.3 minutes on average, 3 games of 16 with no winner after 45 minutes
+ 32.2 minutes, all 16 have a winner
- Autumn and Winter: 39.2 minutes, 6 of 16 with no winner after 45 minutes
+ 37.2 minutes, 1 of 16
- New Twisted Treeline: 38.0 minutes, 3 of 16 with no winner after 60 minutes
+ 26.9 minutes, all 16 have a winner
- Old Twisted Treeline: 59.3 minutes, 7 of 8 with no winner after 60 minutes
+ 43.7 minutes, all 8 have a winner
```
What they do differently:
```diff
- After a won fight, some went home to shop or stayed with the minions
+ They go on together: turret, inhibitor or nexus, and Baron on Summoner's Rift
- They gave up a siege as soon as an enemy showed up anywhere on the map
+ They count only the enemies who can be there within 8 seconds
- Under a base turret without minions, they turned back at its first shot
+ Three or more stay down to 45% of their health
- They could stand still in front of an inhibitor they did not see
+ They walk to it
- Twisted Treeline: hard bots avoided even fights
+ They take them, and leave later
```
**Known limits**
- About 7 turret attacks in 10 on Summoner's Rift still come to nothing.
- The new bots did not beat the previous ones clearly on Summoner's Rift: 9 won, 6 lost, 1 without a winner.
- Games on the old Twisted Treeline are still long.
